using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace StatWarp.UI;

public partial class MainWindow : Window
{
    private const int MaxRows = 1000;          // rows shown in the grid
    private const int MaxResults = 20_000_000; // stops a scan for 0 from using all the memory

    private readonly DispatcherTimer _refreshTimer = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private readonly DispatcherTimer _freezeTimer = new() { Interval = TimeSpan.FromMilliseconds(100) };

    private List<ProcessItem> _processes = [];
    private List<ResultRow> _rows = [];
    private MemoryScanner? _scanner;
    private Task _scan = Task.CompletedTask;
    private CancellationTokenSource? _scanCancel;
    private bool _hasScanned;
    private bool _detaching;

    public MainWindow()
    {
        InitializeComponent();
        _refreshTimer.Tick += async (_, _) => await RefreshValuesAsync();
        _freezeTimer.Tick += (_, _) => WriteFrozen();
        Loaded += async (_, _) => await LoadProcessesAsync();
    }

    // ---- Process picker ----

    private async Task LoadProcessesAsync()
    {
        RefreshButton.IsEnabled = false;
        try
        {
            _processes = await Task.Run(ProcessItem.LoadAll);
            ApplyFilter();
        }
        catch (Win32Exception ex)
        {
            StatusText.Text = $"Could not list the programs: {ex.Message}";
        }
        finally
        {
            RefreshButton.IsEnabled = true;
        }
    }

    private void ApplyFilter()
    {
        int? selected = (ProcessList.SelectedItem as ProcessItem)?.Pid;
        var filter = FilterBox.Text.Trim();
        var shown = _processes
            .Where(p => (p.HasWindow || ShowAllBox.IsChecked == true) && (filter == "" || p.Matches(filter)))
            .ToList();
        ProcessList.ItemsSource = shown;
        ProcessList.SelectedItem = shown.Find(p => p.Pid == selected);
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadProcessesAsync();

    private void Filter_Changed(object sender, RoutedEventArgs e) => ApplyFilter();

    private void ProcessList_SelectionChanged(object sender, RoutedEventArgs e) => UpdateButtons();

    private async void ProcessList_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        // Ignore double-clicks on the header, scroll bar and empty space.
        if ((e.OriginalSource as FrameworkElement)?.DataContext is ProcessItem item) await AttachAsync(item);
    }

    private async void Attach_Click(object sender, RoutedEventArgs e)
    {
        if (ProcessList.SelectedItem is ProcessItem item) await AttachAsync(item);
    }

    private async void Detach_Click(object sender, RoutedEventArgs e) => await DetachAsync("Detached.");

    private async Task AttachAsync(ProcessItem item)
    {
        if (_detaching) return;

        MemoryScanner scanner;
        try
        {
            scanner = new MemoryScanner(item.Pid);
        }
        catch (Win32Exception ex)
        {
            var reason = new Win32Exception(ex.NativeErrorCode).Message;
            StatusText.Text = $"Could not open {item.Name}.";
            MessageBox.Show(this,
                $"Could not open {item.Name} (PID {item.Pid}): {reason}\n\n"
                + "If the program is still running, close StatWarp, right-click it and choose Run as administrator.",
                "StatWarp", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        await DetachAsync("");
        _scanner = scanner;
        AttachedText.Text = $"{item.Name} (PID {item.Pid})";
        StatusText.Text = "Attached. Type the number you see in the game and press First scan.";
        _refreshTimer.Start();
        _freezeTimer.Start();
        UpdateButtons();
        ScanBox.Focus();
    }

    private async Task DetachAsync(string status)
    {
        if (_scanner is null || _detaching) return;
        _detaching = true;
        _refreshTimer.Stop();
        _freezeTimer.Stop();
        UpdateButtons();

        // The handle must stay open until the scan has stopped using it.
        _scanCancel?.Cancel();
        await _scan;

        _scanner.Dispose();
        _scanner = null;
        _hasScanned = false;
        _detaching = false;
        ShowRows([]);
        AttachedText.Text = "Not attached";
        CountText.Text = "No scan yet.";
        StatusText.Text = status;
        UpdateButtons();
    }

    // ---- Scanning ----

    private void FirstScan_Click(object sender, RoutedEventArgs e) => StartScan(first: true);

    private void NextScan_Click(object sender, RoutedEventArgs e) => StartScan(first: false);

    private void Cancel_Click(object sender, RoutedEventArgs e) => _scanCancel?.Cancel();

    private void ScanBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) StartScan(first: !_hasScanned);
    }

    private void StartScan(bool first)
    {
        if (_scanner is null || _detaching || !_scan.IsCompleted) return;
        if (!TryParse(ScanBox.Text, out int value)) return;
        _scan = ScanAsync(_scanner, value, first);
        UpdateButtons();
    }

    /// <summary>Handles its own errors, so awaiting <see cref="_scan"/> never throws.</summary>
    private async Task ScanAsync(MemoryScanner scanner, int value, bool first)
    {
        using var cancel = _scanCancel = new CancellationTokenSource();
        var timer = System.Diagnostics.Stopwatch.StartNew();
        // Reports arrive for every 1 MB; skip the ones that wouldn't move the bar.
        double shown = 0;
        var progress = new Progress<double>(p =>
        {
            if (_scanCancel != cancel || p - shown < 0.01) return;
            ScanProgress.Value = shown = p;
        });
        StatusText.Text = "Scanning...";
        try
        {
            await Task.Run(() => first
                ? scanner.FirstScan(value, MaxResults, progress, cancel.Token)
                : scanner.NextScan(value, progress, cancel.Token));
            _hasScanned = true;
            ShowResults(scanner.Results);
            StatusText.Text = $"Scan finished in {timer.Elapsed.TotalSeconds:0.0} s.";
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = "Scan cancelled. The previous results are unchanged.";
        }
        catch (Exception ex) when (ex is TooManyResultsException or OutOfMemoryException)
        {
            StatusText.Text = ex.Message;
        }
        finally
        {
            _scanCancel = null;
            ScanProgress.Value = 0;
            // _scan itself completes just after this, so update the buttons once it has.
            _ = Dispatcher.BeginInvoke(UpdateButtons);
        }
    }

    // ---- Results ----

    /// <summary>
    /// Shows the matches. Frozen rows stay in the list, on top, even when they no longer match,
    /// so gold can stay frozen while searching for experience.
    /// </summary>
    private void ShowResults(IReadOnlyList<nint> addresses)
    {
        var frozen = _rows.Where(r => r.IsFrozen).ToList();
        var frozenAddresses = frozen.Select(r => r.Address).ToHashSet();
        var rows = frozen.Concat(addresses.Take(MaxRows)
            .Where(a => !frozenAddresses.Contains(a))
            .Select(a => new ResultRow(a))).ToList();
        foreach (var row in rows) row.Refresh(_scanner!);
        ShowRows(rows);

        CountText.Text = addresses.Count switch
        {
            0 => "No matches. Start again with First scan.",
            1 => "1 match.",
            > MaxRows => $"{addresses.Count:N0} matches, showing the first {MaxRows:N0}. "
                         + "Change the value in the game, then use Next scan.",
            _ => $"{addresses.Count:N0} matches.",
        };
    }

    private void ShowRows(List<ResultRow> rows)
    {
        _rows = rows;
        ResultsGrid.ItemsSource = rows;
    }

    private async Task RefreshValuesAsync()
    {
        if (_scanner is null) return;
        if (_scanner.HasExited)
        {
            await DetachAsync("The program has closed.");
            await LoadProcessesAsync();
            return;
        }
        // Only rows on screen have a container.
        for (int i = 0; i < _rows.Count; i++)
            if (ResultsGrid.ItemContainerGenerator.ContainerFromIndex(i) is not null)
                _rows[i].Refresh(_scanner);
    }

    private void WriteFrozen()
    {
        if (_scanner is null) return;
        foreach (var row in _rows)
            if (row.FrozenValue is int value)
                _scanner.Write(row.Address, value);
    }

    private void ResultsGrid_SelectionChanged(object sender, RoutedEventArgs e) => UpdateButtons();

    private void NewValueBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && SetSelectedButton.IsEnabled) SetSelected_Click(sender, e);
    }

    private void SetSelected_Click(object sender, RoutedEventArgs e) =>
        WriteRows([.. ResultsGrid.SelectedItems.Cast<ResultRow>()]);

    private void SetAll_Click(object sender, RoutedEventArgs e)
    {
        // Leave out frozen rows kept from an earlier search: they are a different value.
        var matches = _scanner!.Results.ToHashSet();
        WriteRows([.. _rows.Where(r => matches.Contains(r.Address))]);
    }

    private void WriteRows(List<ResultRow> rows)
    {
        if (_scanner is null || !TryParse(NewValueBox.Text, out int value)) return;
        int written = rows.Count(r => r.Write(_scanner, value));
        StatusText.Text = written == rows.Count
            ? $"Set {written:N0} address(es) to {value}."
            : $"Set {written:N0} of {rows.Count:N0} addresses to {value}. The others could not be written.";
    }

    // ---- Helpers ----

    private bool TryParse(string text, out int value)
    {
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value)) return true;
        StatusText.Text = $"Type a whole number from {int.MinValue} to {int.MaxValue}, without separators.";
        return false;
    }

    private void UpdateButtons()
    {
        bool attached = _scanner is not null && !_detaching;
        bool idle = _scan.IsCompleted;
        int matches = attached && idle ? _scanner!.Results.Count : 0;

        AttachButton.IsEnabled = ProcessList.SelectedItem is not null && !_detaching;
        DetachButton.IsEnabled = attached;
        WorkPanel.IsEnabled = attached;
        FirstScanButton.IsEnabled = idle;
        NextScanButton.IsEnabled = idle && matches > 0;
        CancelButton.IsEnabled = !idle;
        SetSelectedButton.IsEnabled = idle && ResultsGrid.SelectedItems.Count > 0;
        SetAllButton.IsEnabled = matches is > 0 and <= MaxRows;
    }
}
