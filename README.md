# statwarp

A minimal game value editor for Windows: find a number (gold, experience, creature
count, ammo) in a running single-player game's memory and change it. Searches for 4-byte whole
numbers (Int32) at any byte position, so it also finds values in tightly packed older games
such as Heroes of Might & Magic III.

Website: [statwarp.com](https://statwarp.com)

<img src="docs/screenshot.png" alt="StatWarp desktop app with a value found, set to 99999 and frozen" width="800">

## Download

**[Download StatWarp.exe](https://github.com/yaplex/statwarp/releases/latest/download/StatWarp.exe)**
and run it. There is nothing to install. It needs 64-bit Windows 10 or 11.

Windows may show a warning the first time; see [Windows warnings](#windows-warnings).
Older versions are on the [Releases page](https://github.com/yaplex/statwarp/releases).

## Desktop app

1. Start the game, pick it from the list and press **Attach**. Use **Filter** to find it by name,
   or tick **Show programs without a window** if it isn't listed.
2. Type the number you see in the game and press **First scan**.
3. Change the number in the game, type the new one and press **Next scan**. Repeat until 1–3
   matches remain.
4. Type a **New value**, then press **Set selected** or **Set all**. Tick **Frozen** to keep a
   value from changing.

The list shows the first 1,000 matches. Frozen rows stay on top when you search for something else.

If StatWarp can't open the game, close it and start it again with **Run as administrator**.

### Windows warnings

`StatWarp.exe` isn't code-signed, so Windows may warn you about a downloaded copy:

- **"Windows protected your PC" (SmartScreen):** click **More info**, then **Run anyway**.
- **Antivirus alerts:** StatWarp reads and changes another program's memory, which some antivirus
  tools treat as suspicious.

Only run a copy you downloaded from this repo's
[Releases page](https://github.com/yaplex/statwarp/releases) or built yourself from the source.

## Repo layout

- `apps/desktop/`: the .NET solution with the desktop app, the console app, their shared library and a
  fake game to practise on.
- `apps/site/`: the public website ([Astro](https://astro.build)); see its [README](apps/site/README.md).

## Build from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download). Run the desktop app from the repo
folder:

```powershell
dotnet run --project apps\desktop\StatWarp.UI
```

Or build the single `.exe`:

```powershell
dotnet publish apps\desktop\StatWarp.UI -o publish
```

This creates `publish\StatWarp.exe` (about 62 MB), which runs without .NET installed.

## Console app

The console app isn't in the download, so it needs the .NET 10 SDK too. Open a terminal in the repo
folder.

1. Start the game first.
2. Start StatWarp:

   ```powershell
   dotnet run --project apps\desktop\StatWarp
   ```

   It lists the programs that have a window open. Type the number of the game and press Enter.

   Or name the game's process (with or without `.exe`, spaces are fine) or its PID:

   ```powershell
   dotnet run --project apps\desktop\StatWarp -- "HOMM3 2.0.exe"
   dotnet run --project apps\desktop\StatWarp -- 15656
   ```

3. If it says it can't open the process, run the same command from a terminal opened with
   **Run as administrator**.

You can also open `apps\desktop\StatWarp.sln` in Visual Studio, set **StatWarp** as the startup project and
press F5 (or **StatWarp.UI** for the desktop app).
`dotnet run` builds automatically; to only build, run
`dotnet build apps\desktop`.

### Finding and changing a value

At the `>` prompt:

```text
> scan 54355         # search for the number you see in the game
  (change it in the game: spend gold, gain experience, ...)
> next 52855         # keep only places that now hold the new number
                     # repeat until 1–3 addresses remain
> list               # show results: [index] address = current value
> set 0 99999        # write 99999 to result [0]   (or: set all 99999)
> freeze 0 99999     # keep rewriting it every 100 ms; 'unfreeze' to stop
> quit
```

The number in `set 0` / `freeze 0` is the result's index in the list (`[0]`, `[1]`, ...), not
a value. The game may only show the new value after the screen redraws.

### Tips

- An unusual number (54355) often gives 1 result right away. A common one (25, 1000) gives
  many, so it takes a few rounds of `next`.
- If `next` shows 0 addresses, start over with `scan <current value>`. Common causes: the value
  changed again before you scanned, or the number on screen isn't the stored one (for example a
  stat that includes artifact bonuses).
- Creature counts: change the count without moving the stack to another slot (for example,
  shift-drag to split 1 creature off). Moving or merging stacks moves the value in memory too.
  Don't scan during combat; the game uses a temporary copy there.
- Addresses change every time the game restarts, so scan again each session.

## Practise on the fake game

`apps/desktop/TestTarget` is a tiny console "game" with money = 1000. Open two terminals:

```powershell
# Terminal 1: the fake game (+ earns 10, - spends 10, q quits)
dotnet run --project apps\desktop\TestTarget

# Terminal 2: StatWarp attached to it
dotnet run --project apps\desktop\StatWarp -- TestTarget
```

In the desktop app, tick **Show programs without a window** if TestTarget isn't listed.

In the console app: `scan 1000`, press `-` in the game, `next 990`, `set 0 99999`.

## Limits

- Offline / single-player games only. Online games keep values on the server, and anti-cheat
  systems detect memory editing and ban accounts.
- 4-byte whole numbers only. Values stored as 1 or 2 bytes (some hero stats), as decimals
  (float/double), or encrypted won't be found.

## License

[MIT](LICENSE)
