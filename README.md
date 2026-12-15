# Silksong Fishing

A fishing mod for Hollow Knight: Silksong – Sea of Sorrow. Wait for a reelbug to bite, then press the reel button once to start the minigame. Hold the button to raise the bar and release it to lower it. Keep the reelbug marker inside the bar until the catch meter fills. There is no time limit. The reelbug escapes when the meter empties.

## Fishing modes

Launch the mod once, close the game, then edit `BepInEx/config/local.silksongfishing.diagnostics.cfg` and relaunch. Choose one value for `Mode` under `[Fishing]`.

- `Mode = Species` (default) gives all 60 collectible reelbugs individual movement paths, catch windows and meter rates. Sea Slug drifts slowly, Bone Worm hides low before lunging, and Flit darts near the surface. Junk and unrecognized catches use Classic.
- `Mode = Classic` restores the shared movement, 30% catch window and meter rates from 0.4.1 for every catch.

Both modes use the same anonymous marker. The fishing HUD keeps the species hidden until the catch.

## Build

Use the .NET 10 SDK. Set the paths to your BepInEx core folder and to the game's managed assemblies.

```sh
dotnet build -c Release -p:BepInExCore="/path/to/BepInEx/core" -p:SilksongManaged="/path/to/Hollow Knight Silksong_Data/Managed"
```

## Test

Install [BepInEx for Silksong](https://github.com/silksong-modding/BepInExPack-Silksong), then copy `bin/Release/netstandard2.1/SilksongFishing.dll` to `BepInEx/plugins/SilksongFishing/`. Launch the game through BepInEx, fish with the Linecaster, and check the minigame result. For diagnostics, look for `Silksong Fishing` in `BepInEx/LogOutput.log`.
