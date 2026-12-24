using System.Diagnostics;
using StatWarp;

Console.WriteLine("StatWarp - simple game value editor (Int32)");
Console.WriteLine("Use only with single-player/offline games.\n");

// Join all args so names with spaces work without quotes, e.g. HOMM3 2.0.exe
var process = args.Length > 0 ? FindProcess(string.Join(' ', args)) : PickProcess();
if (process is null) return 1;

using var scanner = new MemoryScanner(process.Id);
Console.WriteLine($"Attached to {process.ProcessName} (PID {process.Id}).");
PrintHelp();

var frozen = new Dictionary<nint, int>();
using var freezeTimer = new Timer(_ =>
{
    lock (frozen)
        foreach (var (addr, val) in frozen)
            scanner.Write(addr, val);
}, null, 0, 100);

while (true)
{
    Console.Write("> ");
    var line = Console.ReadLine();
    if (line is null) break;
    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (parts.Length == 0) continue;

    try
    {
        switch (parts[0].ToLowerInvariant())
        {
            case "scan":
                Console.WriteLine($"Found {scanner.FirstScan(int.Parse(parts[1]))} addresses.");
                ShowIfFew();
                break;

            case "next":
                Console.WriteLine($"{scanner.NextScan(int.Parse(parts[1]))} addresses left.");
                ShowIfFew();
                break;

            case "list":
                ShowResults(50);
                break;

            case "set":
                foreach (var addr in Targets(parts[1]))
                    Console.WriteLine(scanner.Write(addr, int.Parse(parts[2]))
                        ? $"  0x{addr:X} = {parts[2]}"
                        : $"  0x{addr:X}: write failed");
                break;

            case "freeze":
                lock (frozen)
                    foreach (var addr in Targets(parts[1]))
                        frozen[addr] = int.Parse(parts[2]);
                Console.WriteLine($"Freezing {frozen.Count} address(es).");
                break;

            case "unfreeze":
                lock (frozen) frozen.Clear();
                Console.WriteLine("Unfrozen.");
                break;

            case "help":
                PrintHelp();
                break;

            case "quit" or "exit":
                return 0;

            default:
                Console.WriteLine("Unknown command. Type 'help'.");
                break;
        }
    }
    catch (Exception ex) when (ex is FormatException or IndexOutOfRangeException or ArgumentOutOfRangeException)
    {
        Console.WriteLine("Bad arguments. Type 'help'.");
    }
}
return 0;

IEnumerable<nint> Targets(string which) =>
    which.Equals("all", StringComparison.OrdinalIgnoreCase)
        ? scanner.Results.ToList()
        : [scanner.Results[int.Parse(which)]];

void ShowIfFew()
{
    if (scanner.Results.Count is > 0 and <= 10) ShowResults(10);
}

void ShowResults(int max)
{
    for (int i = 0; i < Math.Min(max, scanner.Results.Count); i++)
    {
        var addr = scanner.Results[i];
        var current = scanner.TryRead(addr, out int v) ? v.ToString() : "?";
        Console.WriteLine($"  [{i}] 0x{addr:X}  = {current}");
    }
    if (scanner.Results.Count > max)
        Console.WriteLine($"  ... and {scanner.Results.Count - max} more");
}

static void PrintHelp() => Console.WriteLine("""
    Commands:
      scan <value>          first search for a value
      next <value>          keep only addresses that now hold this value
      list                  show current results
      set <index|all> <v>   write a value
      freeze <index|all> <v> keep rewriting a value every 100 ms
      unfreeze              stop freezing
      quit
    """);

static Process? FindProcess(string nameOrPid)
{
    if (int.TryParse(nameOrPid, out int pid))
    {
        try { return Process.GetProcessById(pid); }
        catch (ArgumentException) { Console.WriteLine($"No process with PID {pid}."); return null; }
    }
    var name = nameOrPid.Trim().Trim('"');
    if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
    var matches = Process.GetProcessesByName(name);
    if (matches.Length == 0) Console.WriteLine($"No process named '{nameOrPid}'.");
    return matches.FirstOrDefault();
}

static Process? PickProcess()
{
    var list = Process.GetProcesses()
        .Where(p => p.MainWindowHandle != 0)   // only apps with a window, like games
        .OrderBy(p => p.ProcessName)
        .ToList();
    for (int i = 0; i < list.Count; i++)
        Console.WriteLine($"  [{i}] {list[i].ProcessName} (PID {list[i].Id})  {list[i].MainWindowTitle}");
    Console.Write("Pick a number, or type a process name / PID: ");
    var input = Console.ReadLine()?.Trim() ?? "";
    if (int.TryParse(input, out int idx) && idx >= 0 && idx < list.Count) return list[idx];
    return FindProcess(input);
}
