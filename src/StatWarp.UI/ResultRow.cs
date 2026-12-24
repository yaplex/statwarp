using System.ComponentModel;

namespace StatWarp.UI;

/// <summary>One address in the results grid.</summary>
public sealed class ResultRow(nint address) : INotifyPropertyChanged
{
    private int? _value;
    private int? _frozenValue;

    public event PropertyChangedEventHandler? PropertyChanged;

    public nint Address { get; } = address;
    public string AddressText => $"0x{Address:X}";
    public string ValueText => _value?.ToString() ?? "?";

    /// <summary>The value to keep writing, or null when the row isn't frozen.</summary>
    public int? FrozenValue => _frozenValue;

    /// <summary>Freezes the row at its current value. Does nothing if the value can't be read.</summary>
    public bool IsFrozen
    {
        get => _frozenValue is not null;
        set
        {
            _frozenValue = value ? _value : null;
            Notify(nameof(IsFrozen));
        }
    }

    public void Refresh(MemoryScanner scanner) => Show(scanner.TryRead(Address, out int v) ? v : null);

    /// <summary>Writes the value. A frozen row stays frozen, at the new value.</summary>
    public bool Write(MemoryScanner scanner, int value)
    {
        if (!scanner.Write(Address, value)) return false;
        if (IsFrozen) _frozenValue = value;
        Show(value);
        return true;
    }

    private void Show(int? value)
    {
        if (_value == value) return;
        _value = value;
        Notify(nameof(ValueText));
    }

    private void Notify(string property) => PropertyChanged?.Invoke(this, new(property));
}
