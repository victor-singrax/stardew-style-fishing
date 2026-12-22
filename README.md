# Stardew-Style Fishing

A fishing mod for Hollow Knight: Silksong – Sea of Sorrow. Wait for a reelbug to bite, then press the reel button once to start the minigame. Once the minigame starts, hold RB or A on an Xbox controller, or F or Space on a default keyboard, to raise the bar. Release all of those buttons to lower it. Holding more than one raises the bar at the same speed. Keep the reelbug marker inside the bar until the catch meter fills. There is no time limit. The reelbug escapes when the meter empties.

## Installation

Install with a mod manager from [Thunderstore](https://thunderstore.io/c/hollow-knight-silksong/p/Singrax/StardewStyleFishing/). For manual installation, download the ZIP from [Nexus Mods](https://www.nexusmods.com/hollowknightsilksong/mods/1571) or [GitHub Releases](https://github.com/victor-singrax/stardew-style-fishing/releases/latest) and follow the steps below.

1. Close Hollow Knight: Silksong and install [BepInEx 5 for Silksong](https://github.com/silksong-modding/BepInExPack-Silksong). The game must include the Sea of Sorrow fishing content.
2. Extract the **StardewStyleFishing** ZIP into the game folder, next to the executable. The DLL should be at `BepInEx/plugins/StardewStyleFishing/StardewStyleFishing.dll`.
3. Launch the game through BepInEx. The mod creates `BepInEx/config/StardewStyleFishing.cfg` automatically.

The ZIP includes the core plugin and a separate settings plugin, `StardewStyleFishing.ModMenu.dll`. Install both in the same folder if you use ModMenu. Without ModMenu, you can omit the settings DLL. If it is present, BepInEx logs a missing dependency for Stardew-Style Fishing Settings and skips that plugin. The core still runs. Install only one copy of each DLL. The GitHub source archives are for developers.

**Optional integrations:** ModMenu adds title-screen settings. AssetHelper adds the Fishing tab and Linecaster catalog shortcut. Install their dependencies separately. Neither is bundled in the ZIP. The fishing minigame works without these integrations.

## Settings

With [ModMenu 1.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/ModMenu/) installed, open **Options → Mods → Stardew-Style Fishing** from the title screen. Settings apply when you enter a save and are shared across slots. To change them again, return to the title screen, edit the options, and reload your save.
Use **Visuals → Color Preview** to compare the common, Lava and Lifeblood HUD colors side by side. Cycle through the classic palette and the area palettes without changing your active theme.

Under **Advanced → Feedback**, `Rumble` defaults to OnTarget. During a catch, the original vibration continues while the fish is inside the bar and stops as soon as it leaves. Original keeps normal game vibration throughout. Pulses gives brief cues on bite, catch and escape. Silent mutes rumble during the minigame. These modes respect the game's vibration setting and affect the whole gamepad mix, including ambient rumble.

Paths are edited only in the config file. Use **Advanced → Restore Defaults** to reset every mod setting across all slots, including custom ratings and paths. Choose Cancel to keep your changes. This does not modify save files. Under Advanced, choose a species range and use left/right to adjust ratings. Text fields require a keyboard and save valid edits when you leave the field.

Practice and diagnostic tracing are off by default. Enable `TraceStates` under Logging to troubleshoot fishing.

For ModMenu 1.0.0, use UnityHelper 1.2.0 or newer. The package lists UnityHelper 1.0.1, which lacks a method called when ModMenu adds its Options button.

The same settings are available in `BepInEx/config/StardewStyleFishing.cfg`. Edit the file from the title screen and load a save to apply the changes. Set `EnableMinigame = false` under `[Quality of Life and Optional Features]` to use vanilla reeling while keeping the catalog, lure switching and bite wait settings available. The minigame is enabled by default. When enabled, choose a value for `Mode` under `[Fishing]`.

Under **Fishing → Bar Physics**, choose `Inertia` (default) or `Classic`. With inertia, hold to accelerate upward and release to fall. Press just before reaching the bottom to soften the bounce. Practice uses the same physics. In the `[Fishing]` section, tune `RiseAcceleration`, `Gravity`, `MaxRiseSpeed`, `MaxFallSpeed` and `BounceStrength`. Set `BarPhysics = Classic` for instant direction changes with the original `RiseSpeed` and `FallSpeed`.

- `Mode = Species` (default) gives all 60 collectible reelbugs individual movement paths and meter rates. Sea Slug drifts slowly, Bone Worm hides low before lunging, and Flit darts near the surface. Junk and unrecognized catches use Classic.
- In **Fishing → Fish Movement**, `Dynamic` (default) samples each species’ path for destinations and timing, with variable pauses, bursts and excursions away from the edges. Choose `Fixed` for the original repeating path. For the previous meter balance, use 27 gain and 17 loss per second.
  Dynamic fish alternate active bursts with slow hovering at their preferred depth, including both ends of the track. Rest duration ranges from 3.5–3.8 seconds at rating 0 to 2–2.3 seconds at rating 100, independent of FishSpeed.
- `Mode = Classic` restores the shared movement, 30% catch window and meter rates from 0.4.1 for every catch.

Both modes use an anonymous marker. The fishing HUD keeps the species hidden until the catch.

## Linecaster catalog

After unlocking the Linecaster, cycle past the map to the experimental **Fishing** inventory tab. Alternatively, highlight the Linecaster in the tools inventory and press **Pause** (Start on most controllers) or **F6**. Use the usual navigation controls to browse the mansion's original collection board. Press Back to return to the Linecaster. The shortcut label is in English. The board uses the game's language.

The catalog shows deposited reelbugs and those currently in your inventory. Two independent toggles start off each time the board opens.

- **X / F7** toggles fishing spots and lures for every species, including caught Reelbugs.
- **Y / F9** shows names, dimmed icons and descriptions. The empty rings remain visible.

Use both to see all details. Toggle either again to hide it.

The description groups fishing destinations by lure, with the in-game lure icon and localized name. Sub-pools in the same area are grouped together. These are base-game locations even when the global fishing pool is enabled.

Browsing does not deposit catches, mark them as read at the mansion, or claim rewards. Set `LinecasterCatalog = false` under `[Quality of Life and Optional Features]` to disable both access points.

This feature requires [AssetHelper](https://github.com/silksong-modding/Silksong.AssetHelper) and its dependencies (I18N, MonoDetour and the MonoDetour BepInEx 5 adapter). The first launch may take longer while AssetHelper prepares the board from your installed game. The mod does not redistribute the board.

## All reelbugs in any water

Set `AllReelbugsInAnyWater = true` under `[Quality of Life and Optional Features]` for an equal chance to hook any collectible reelbug at each valid fishing spot, regardless of region or lure. Cast away from the edge as usual. Special one-off catches still use the game's rules. This option is off by default and works with or without the minigame.

Set `PreferUncaughtReelbugs = true` under `[Quality of Life and Optional Features]` to prioritize species you have never caught. With the normal pool, the spot and lure still determine which species are eligible. With the global pool, the entire catalog is eligible. The usual pool resumes once every eligible species has been caught. The option is off by default.

## Lures and bite timing

Under `[Quality of Life and Optional Features]`, use `ChangeLureAnywhere = true` to cycle through unlocked lures with the usual inventory action away from a bench. Set it to `false` to restore the bench requirement. This option applies only to the Linecaster lure selector.

- `SkipJunkMinigame = true` — Skip the minigame for junk. AutoHook also reels it in automatically. Requires EnableMinigame.
- `RemoveJunk = false` — Exclude junk from fishing rolls.
- `FishDirectToInventory = false` — Send successfully caught fish straight to the inventory, skipping the normal retrieval.
- `AutoHook = false` — Automatically hook fish and junk. You still need to win any active minigame. Requires EnableMinigame.
- `ShowReelbugIcon = false` — Show the hooked species using its in-game collection icon. Overrides LureIcons. Uses the usual marker only when the species icon is unavailable.

By default, `BiteWaitMultiplier = 0.5` halves the initial wait and `MaxNibbles = 2` allows up to two false bites per cast. Existing settings are preserved when updating. Set both to `0` to skip the initial wait and false bites. For the original game timing, use `BiteWaitMultiplier = 1` and `MaxNibbles = -1`. These settings also apply when the minigame is disabled.

## HUD themes

Set `Theme = Area` (default) or `Theme = Classic` under `[HUD]`. Area colors the track and catch window from the current fishing zone. Fishing zones have editable six-digit RGB values under `[Area Colors]`. The fish icon follows the equipped lure. Set `LureIcons = false` under `[HUD]` to use the classic icon independently of the meter effects. Global catches use the fishing location, keeping the species a surprise.

Contaminated water in the Putrified Ducts uses the Bilewater tint. Pale Lake uses the Aqueduct tint. Pharloom Bay, Bay Fort and Undersea use the classic HUD, while the Drowned Depths use Kelp Forest.

Classic uses `[Colors]` everywhere. Zones without a fishing palette also use these colors. HUD themes work independently of the fishing difficulty mode.

The progress meter follows the equipped lure in both themes. The standard lure uses the classic meter. Lava adds flowing gold streaks and Lifeblood adds rising blue lights. Set `LureMeterEffects = false` under `[HUD]` for a classic meter with every lure. Edit `LavaMeter` and `LifebloodMeter` under `[Colors]` to customize the outer glow.

## Adjusting difficulty

Close the game before editing the configuration and restart to apply changes. Use a decimal point and omit the multiplier suffix. Existing settings are preserved. To reset an option, remove its line and relaunch.

```ini
[Quality of Life and Optional Features]
ChangeLureAnywhere = true
MaxNibbles = 2
BiteWaitMultiplier = 0.5

[Fishing]
Mode = Species
FishMovement = Dynamic
StartingProgress = 30
DifficultyMultiplier = 1
GainPerSecond = 25
LossPerSecond = 23
CatchWindow = 30
```

The meter starts at 30% in both modes. The multiplier divides gain and multiplies loss after species adjustments. For example, Classic at 0.75 gains about 33.33 percentage points per second and loses 17.25. At 1.25 it gains 20 and loses 28.75. The multiplier leaves movement and window size alone.

- **Fishing** controls starting progress, meter rates, window height, starting position, rise and fall speeds, and fish speed.
- **Classic** controls both waves that drive the shared movement.
- **Species** controls how much ratings affect meter rates. A rating of 50 uses base values. Ratings above 50 apply half the usual adjustment per point to ease difficult catches. Set both variations to zero for identical rates. CatchWindow sets the height for every species.
- **Ratings** and **Paths** use internal species names. Each path starts at 50% height. For example, `Sea Slug = 61:104 37:148 50:107` moves to 61% over 1.04 seconds, then 37% over 1.48 seconds, then back to center over 1.07 seconds. Repeat a height to pause. Invalid sequences fall back to the built-in path.
- **Logging** controls detailed fishing state traces.
- **HUD** and **Colors** control positioning, scale, opacity, transitions, meter corners, glow and artwork tints.

## Perfect catches

Perfect catches ignore misses during the first 0.5 seconds. Afterward, each miss can last up to 0.15 seconds. Returning to the window resets the timer. A longer miss breaks Perfect for the rest of that catch. A perfect win triggers a gold sweep, silk sparks, a short "Perfect!" label and a game pickup sound. The effect is cosmetic and works in practice too. The mod uses the loaded Trajan Pro font and shiny item pickup sound when available, with other game UI assets as fallbacks.

Under `[Perfect Catch]`, use `Enabled` to toggle the feature or `GracePeriod` to adjust the allowance in seconds. Use `InitialGracePeriod` to adjust the opening interval. Set both periods to zero for strict tracking. Toggle `ShowText`, `Particles` and `Sound` independently. `SoundVolume` ranges from 0 to 1 and defaults to 0.7.

## Fishing practice

Practice is off by default. Set `PracticeMode = true` under `[Debug]` and load a save. Pause during gameplay and press **F8** to open practice. Page Up and Page Down cycle through the 60 configured species in rating order. Type a rating from 0 to 100 or adjust it with + and - (hold Shift for steps of ten). Home restores that species’ configured rating. The selected path stays fixed when adjusting the rating.

Press **R** to start or retry. Hold Space, F, RB or A to raise the bar. Each result shows elapsed time and the percentage of time on target. F8 closes practice. Resuming gameplay also ends practice. Practice uses your current difficulty settings and grants no catches.

## AI Usage

I designed the fishing mechanics, playtested the mod in Silksong, and tuned the difficulty and visuals through repeated testing. I used OpenAI Codex to generate most of the code and help with debugging, HUD elements, and documentation.

## Build

Use the .NET 10 SDK. Provide AssetHelper 1.3.2 and ModMenu 1.0.0 as build references. Both are optional at runtime. Build the menu project to produce both DLLs. Set the paths to your BepInEx core folder and to the game's managed assemblies.

```sh
dotnet build Menu/FishingMenu.csproj -c Release -p:AssetHelperAssembly="/path/to/AssetHelper.dll" -p:ModMenuAssembly="/path/to/Silksong.ModMenu.dll" -p:BepInExCore="/path/to/BepInEx/core" -p:SilksongManaged="/path/to/Hollow Knight Silksong_Data/Managed"
```

## Test

Check the title screen with neither optional plugin, each plugin separately, and both together. Confirm that Play and Options appear and that the log has no type loading errors.

Install [BepInEx for Silksong](https://github.com/silksong-modding/BepInExPack-Silksong), then copy both StardewStyleFishing DLLs from `Menu/bin/Release/netstandard2.1/` to `BepInEx/plugins/StardewStyleFishing/`. Launch the game through BepInEx, fish with the Linecaster, and check the minigame result. To test the catalog, check the shortcut on both an equipped and an unequipped Linecaster, browse a known and an unknown entry, then close and reopen the board. Verify that lure switching still works and Pause behaves normally on other tools. For diagnostics, look for `Stardew-Style Fishing` in `BepInEx/LogOutput.log`.
