using System.ComponentModel;
using System.Runtime.InteropServices;
using static StatWarp.Native;

namespace StatWarp;

/// <summary>
/// Finds Int32 values in another process's memory and narrows the matches down
/// over repeated scans, the way ArtMoney's "search / filter" works.
/// </summary>
public sealed class MemoryScanner : IDisposable
{
    private const int ChunkSize = 1 << 20; // read regions 1 MB at a time

    private readonly nint _handle;
    private List<nint> _results = [];

    public IReadOnlyList<nint> Results => _results;

    /// <summary>True once the target process has ended.</summary>
    public bool HasExited => GetExitCodeProcess(_handle, out uint code) && code != STILL_ACTIVE;

    public MemoryScanner(int pid)
    {
        _handle = OpenProcess(
            PROCESS_VM_READ | PROCESS_VM_WRITE | PROCESS_VM_OPERATION | PROCESS_QUERY_INFORMATION,
            false, pid);
        if (_handle == 0)
            throw new Win32Exception(Marshal.GetLastWin32Error(),
                "Could not open the process. Try running StatWarp as Administrator.");
    }

    /// <summary>
    /// Scans all writable memory for the value and replaces the result list.
    /// Checks every byte offset, not just multiples of 4: older games like HoMM3
    /// pack their structs, so values can sit at odd addresses.
    /// Cancelling, or finding more than <paramref name="maxResults"/>, throws and keeps the old results.
    /// </summary>
    /// <param name="progress">Receives the fraction done, from 0 to 1.</param>
    /// <exception cref="TooManyResultsException">More than <paramref name="maxResults"/> matches.</exception>
    public unsafe int FirstScan(int value, int maxResults = int.MaxValue,
        IProgress<double>? progress = null, CancellationToken cancel = default)
    {
        var found = new List<nint>();
        var buffer = new byte[ChunkSize];
        var pattern = BitConverter.GetBytes(value);
        var regions = ScannableRegions();
        long total = regions.Sum(r => r.Size), done = 0;

        foreach (var (start, regionSize) in regions)
        {
            long regionEnd = start + regionSize;
            // Step back 3 bytes per chunk so a value straddling two chunks is still found.
            for (long chunk = start; chunk < regionEnd - 3; chunk += ChunkSize - 3)
            {
                cancel.ThrowIfCancellationRequested();
                progress?.Report((double)(done + chunk - start) / total);

                int size = (int)Math.Min(ChunkSize, regionEnd - chunk);
                nint read;
                fixed (byte* p = buffer)
                {
                    if (!ReadProcessMemory(_handle, (nint)chunk, p, size, out read))
                        continue; // page may have changed since VirtualQueryEx; skip it
                }
                var span = buffer.AsSpan(0, (int)read);
                int offset = 0;
                while (offset <= span.Length - 4)
                {
                    int hit = span[offset..].IndexOf(pattern); // vectorized search
                    if (hit < 0) break;
                    if (found.Count >= maxResults) throw new TooManyResultsException(maxResults);
                    found.Add((nint)(chunk + offset + hit));
                    offset += hit + 1;
                }
            }
            done += regionSize;
        }

        _results = found;
        return found.Count;
    }

    /// <summary>
    /// Keeps only the previous results that now hold the new value.
    /// Cancelling throws and keeps the old results.
    /// </summary>
    public int NextScan(int value, IProgress<double>? progress = null, CancellationToken cancel = default)
    {
        var kept = new List<nint>();
        for (int i = 0; i < _results.Count; i++)
        {
            if (i % 4096 == 0)
            {
                cancel.ThrowIfCancellationRequested();
                progress?.Report((double)i / _results.Count);
            }
            if (TryRead(_results[i], out int v) && v == value) kept.Add(_results[i]);
        }
        _results = kept;
        return kept.Count;
    }

    public unsafe bool TryRead(nint address, out int value)
    {
        int v = 0;
        bool ok = ReadProcessMemory(_handle, address, (byte*)&v, sizeof(int), out var read)
                  && read == sizeof(int);
        value = v;
        return ok;
    }

    public unsafe bool Write(nint address, int value) =>
        WriteProcessMemory(_handle, address, (byte*)&value, sizeof(int), out var written)
        && written == sizeof(int);

    private List<(long Start, long Size)> ScannableRegions()
    {
        var regions = new List<(long, long)>();
        var infoSize = (nint)Marshal.SizeOf<MEMORY_BASIC_INFORMATION>();
        nint address = 0;
        while (VirtualQueryEx(_handle, address, out var info, infoSize) != 0)
        {
            if (IsScannable(info)) regions.Add((info.BaseAddress, info.RegionSize));
            long next = (long)info.BaseAddress + info.RegionSize;
            if (next <= address) break;
            address = (nint)next;
        }
        return regions;
    }

    private static bool IsScannable(MEMORY_BASIC_INFORMATION info)
    {
        if (info.State != MEM_COMMIT) return false;
        if ((info.Protect & (PAGE_GUARD | PAGE_NOACCESS)) != 0) return false;
        const uint writable = PAGE_READWRITE | PAGE_WRITECOPY | PAGE_EXECUTE_READWRITE | PAGE_EXECUTE_WRITECOPY;
        return (info.Protect & writable) != 0;
    }

    public void Dispose() => CloseHandle(_handle);
}

public sealed class TooManyResultsException(int limit)
    : Exception($"More than {limit:N0} matches. Search for a less common value.");
