using System.Diagnostics;

namespace StatWarp.UI;

/// <summary>One entry in the process picker.</summary>
public sealed record ProcessItem(int Pid, string Name, string Title, bool HasWindow)
{
    public static List<ProcessItem> LoadAll()
    {
        var items = new List<ProcessItem>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (process.Id is 0 || process.Id == Environment.ProcessId) continue;
                try
                {
                    items.Add(new(process.Id, process.ProcessName, process.MainWindowTitle,
                        process.MainWindowHandle != 0));
                }
                catch (InvalidOperationException) { } // it exited while we were listing
            }
        }
        return [.. items.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.Pid)];
    }

    public bool Matches(string filter) =>
        Name.Contains(filter, StringComparison.OrdinalIgnoreCase)
        || Title.Contains(filter, StringComparison.OrdinalIgnoreCase)
        || Pid.ToString() == filter;
}
