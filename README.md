# Silksong Fishing

A fishing mod for Hollow Knight: Silksong – Sea of Sorrow. Version 0.4.0 adds fine outlines to the frame, a smaller reelbug marker, a softly rounded meter with a glowing tip, and brief catch and escape animations. Wait for a reelbug to bite, then press the reel button once to start the minigame. Hold the button to raise the bar and release it to lower it. Keep the reelbug marker inside the bar until the catch meter fills. The reelbug escapes if the meter empties or if the round reaches 20 seconds.

Version 0.1.0 is a diagnostics plugin. It logs fishing-related state transitions and reelbug selection to the BepInEx log. The fishing logic was tested on native Linux in 0.2.1: winning led to a normal catch and pickup, and losing triggered the original hook failure.

## Build

Use the .NET 10 SDK. Set the paths to your BepInEx core folder and to the game's managed assemblies.

```sh
dotnet build -c Release -p:BepInExCore="/path/to/BepInEx/core" -p:SilksongManaged="/path/to/Hollow Knight Silksong_Data/Managed"
```

## Test

Install [BepInEx for Silksong](https://github.com/silksong-modding/BepInExPack-Silksong), then copy `bin/Release/netstandard2.1/SilksongFishing.dll` to `BepInEx/plugins/SilksongFishing/`. Launch the game through BepInEx, fish with the Linecaster, and check the minigame result. For diagnostics, look for `Silksong Fishing` in `BepInEx/LogOutput.log`.
