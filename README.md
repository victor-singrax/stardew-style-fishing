# Silksong Fishing

A fishing mod for Hollow Knight: Silksong – Sea of Sorrow. The planned minigame starts when a reelbug bites. Hold the reel button to raise a vertical bar and release it to lower the bar. Keep the reelbug inside the bar to make progress toward the catch.

Version 0.1.0 is a diagnostics plugin. It logs fishing-related state transitions and reelbug selection to the BepInEx log. The original diagnostics build was verified to load on native Linux.

## Build

Use the .NET 10 SDK. Set the paths to your BepInEx core folder and to the game's managed assemblies.

```sh
dotnet build -c Release -p:BepInExCore="/path/to/BepInEx/core" -p:SilksongManaged="/path/to/Hollow Knight Silksong_Data/Managed"
```

## Test

Install [BepInEx for Silksong](https://github.com/silksong-modding/BepInExPack-Silksong), then copy `bin/Release/netstandard2.1/SilksongFishing.dll` to `BepInEx/plugins/SilksongFishing/`. Launch the game through BepInEx, fish with the Linecaster, and look for `Silksong Fishing` in `BepInEx/LogOutput.log`.
