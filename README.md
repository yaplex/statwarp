# statwarp

A minimal ArtMoney-style value editor for Windows: find a number (gold, experience, creature
count, ammo) in a running single-player game's memory and change it. Searches for 4-byte whole
numbers (Int32) at any byte position, so it also finds values in tightly packed older games
such as Heroes of Might & Magic III.

## Requirements

- Windows 10 or 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## How to run

Open a terminal in the repo folder.

1. Start the game first.
2. Start StatWarp:

   ```powershell
   dotnet run --project src\StatWarp
   ```

   It lists the programs that have a window open. Type the number of the game and press Enter.

   Or name the game's process (with or without `.exe`, spaces are fine) or its PID:

   ```powershell
   dotnet run --project src\StatWarp -- "HOMM3 2.0.exe"
   dotnet run --project src\StatWarp -- 15656
   ```

3. If it says it can't open the process, run the same command from a terminal opened with
   **Run as administrator**.

You can also open `StatWarp.sln` in Visual Studio, set **StatWarp** as the startup project and
press F5. `dotnet run` builds automatically; to only build, run `dotnet build`.

## Finding and changing a value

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

`tests/TestTarget` is a tiny console "game" with money = 1000. Open two terminals:

```powershell
# Terminal 1: the fake game (+ earns 10, - spends 10, q quits)
dotnet run --project tests\TestTarget

# Terminal 2: StatWarp attached to it
dotnet run --project src\StatWarp -- TestTarget
```

Then `scan 1000`, press `-` in the game, `next 990`, `set 0 99999`.

## Limits

- Offline / single-player games only. Online games keep values on the server, and anti-cheat
  systems detect memory editing and ban accounts.
- 4-byte whole numbers only. Values stored as 1 or 2 bytes (some hero stats), as decimals
  (float/double), or encrypted won't be found.
