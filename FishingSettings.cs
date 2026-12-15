using System;
using System.Collections.Generic;
using GlobalEnums;
using BepInEx.Configuration;
using UnityEngine;
using System.Globalization;

namespace StardewStyleFishing;

public enum HudTheme
{
    Area,
    Classic
}

internal sealed class FishingSettings
{
    private readonly HudTheme theme;
    private readonly Dictionary<MapZone, Color> areaColors = new();

    internal (Color Frame, Color Meter, Color Glint) GetHudColors()
    {
        if (theme == HudTheme.Area)
        {
            var manager = GameManager.SilentInstance;
            if (manager && manager.gameMap && areaColors.TryGetValue(manager.gameMap.GetCurrentMapZone(), out var accent))
            {
                var frame = FrameTint * Color.Lerp(Color.white, accent, 0.55f);
                var glint = GlowTint * Color.Lerp(Color.white, accent, 0.32f);
                return (frame, accent, glint);
            }
        }
        return (FrameTint, MeterTint, GlowTint);
    }

    internal readonly bool EnableMinigame;
    internal readonly bool AllReelbugsInAnyWater;
    internal readonly bool PreferUncaughtReelbugs;
    internal readonly FishingMode Mode;
    internal readonly bool LinecasterCatalog;
    internal readonly bool ChangeLureAnywhere;
    internal readonly float BiteWaitMultiplier;
    internal readonly float Start, Difficulty, Rise, Fall, MovementSpeed, BarStart;
    internal readonly float Gain, Loss, Window, GainSpread, LossSpread, WindowSpread;
    internal readonly float Amplitude, Frequency, Ripple, RippleFrequency;
    internal readonly float Scale, Horizontal, Vertical, IconScale, Glow, Radius;
    internal readonly float FadeIn, FadeOut, LightTime, DimOpacity, Opacity;
    internal readonly float EntryScale, EntryDrift, WinDrift, EscapeDrift, WinLift, EscapeDrop, WinPulse;
    internal readonly Color FrameTint, MarkerTint, WindowTint, DimTint, MeterTint, GlowTint;
    internal readonly bool Diagnostics;

    internal FishingSettings(ConfigFile file)
    {
        float Number(string section, string key, float initial, float min, float max, string description)
        {
            var range = new AcceptableValueRange<float>(min, max);
            var entry = file.Bind(section, key, initial, new ConfigDescription(description, range));
            if (float.IsNaN(entry.Value) || float.IsInfinity(entry.Value))
                entry.Value = initial;
            return entry.Value;
        }

        Color Tint(string key, string defaultHex, string section = "Colors")
        {
            var entry = file.Bind(section, key, defaultHex, "RGB tint in six hexadecimal digits, for example FFF2D1.");
            string hex = entry.Value.Trim().TrimStart('#');
            if (hex.Length != 6 || !uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgb))
                rgb = uint.Parse(defaultHex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        }

        PreferUncaughtReelbugs = file.Bind(ConfigLayout.Optional, "PreferUncaughtReelbugs", false,
            "Prioritize species you have never caught within the current fishing pool. Uses the full catalog when AllReelbugsInAnyWater is enabled.").Value;
        AllReelbugsInAnyWater = file.Bind(ConfigLayout.Optional, "AllReelbugsInAnyWater", false,
            "Use an equal chance for every collectible reelbug at valid fishing spots, regardless of area or lure.").Value;
        EnableMinigame = file.Bind(ConfigLayout.Optional, "EnableMinigame", true,
            "Replace vanilla reeling with the fishing minigame. Other fishing features remain available when disabled.").Value;
        Mode = file.Bind("Fishing", "Mode", FishingMode.Species,
            "Species uses individual movements and difficulty. Classic shares a single pattern.").Value;
        LinecasterCatalog = file.Bind(ConfigLayout.Optional, "LinecasterCatalog", true,
            "Highlight the Linecaster tool in the inventory, then press Pause (Start on most controllers) or F6 to open the mansion reelbug catalog. Requires AssetHelper.").Value;
        ChangeLureAnywhere = file.Bind(ConfigLayout.Optional, "ChangeLureAnywhere", true,
            "Switch between unlocked Linecaster lures in the inventory without resting at a bench.").Value;
        BiteWaitMultiplier = Number(ConfigLayout.Optional, "BiteWaitMultiplier", 1, 0, 10,
            "Scales the initial wait in water. 1 keeps the original timing, 0.5 halves it, 2 doubles it. Nibbles and the hook reaction window keep their original timing.");
        Start = Number("Fishing", "StartingProgress", 30, 1, 99, "Initial catch meter percentage.") / 100;
        Difficulty = Number("Fishing", "DifficultyMultiplier", 1, 0.05f, 10,
            "Gain is divided by this number and loss is multiplied by it. Use 0.75 for easier, 1 for standard, 1.25 for harder.");
        Gain = Number("Fishing", "GainPerSecond", 27, 0.1f, 100, "Base percentage points gained per second.") / 100;
        Loss = Number("Fishing", "LossPerSecond", 16, 0, 100, "Base percentage points lost per second. Zero disables loss.") / 100;
        Window = Number("Fishing", "CatchWindow", 30, 5, 100, "Base window height as a percentage of the track.") / 200;
        Rise = Number("Fishing", "RiseSpeed", 65, 1, 500, "Track percentage per second while holding the button.") / 100;
        Fall = Number("Fishing", "FallSpeed", 52, 1, 500, "Track percentage per second while released.") / 100;
        BarStart = Number("Fishing", "StartingHeight", 50, 0, 100, "Initial player window center, measured from the bottom.") / 100;
        MovementSpeed = Number("Fishing", "FishSpeed", 1, 0.05f, 5, "Movement speed multiplier for both modes.");

        GainSpread = Number("Species", "GainVariation", 9, 0, 100, "Gain adjustment at rating 0 or 100 in percentage points per second.") / 100;
        LossSpread = Number("Species", "LossVariation", 2.3f, 0, 100, "Loss adjustment at rating 0 or 100 in percentage points per second.") / 100;
        WindowSpread = Number("Species", "WindowVariation", 4.6f, 0, 100, "Window height adjustment at rating 0 or 100 in percentage points.") / 200;
        Amplitude = Number("Classic", "MainAmplitude", 23, 0, 50, "Main wave amplitude in track percent.") / 100;
        Frequency = Number("Classic", "MainFrequency", 1.65f, 0, 20, "Main wave speed in radians per second.");
        Ripple = Number("Classic", "RippleAmplitude", 12, 0, 50, "Secondary wave amplitude in track percent.") / 100;
        RippleFrequency = Number("Classic", "RippleFrequency", 3.2f, 0, 20, "Secondary wave speed in radians per second.");

        theme = file.Bind("HUD", "Theme", HudTheme.Area,
            "Area uses the current map zone for the frame, meter and glint. Classic uses the same Colors settings everywhere.").Value;
        Scale = Number("HUD", "Scale", 1, 0.4f, 1.9f, "Overall HUD scale.");
        Horizontal = Number("HUD", "CenterX", 50, 0, 100, "Track center as a percentage of screen width.") / 100;
        Vertical = Number("HUD", "CenterY", 50, 0, 100, "Track center as a percentage of screen height.") / 100;
        IconScale = Number("HUD", "IconScale", 1, 0.4f, 1.25f, "Reelbug marker scale.");
        Glow = Number("HUD", "Glow", 1, 0, 2, "Meter tip brightness. Zero hides the glint.");
        Radius = Number("HUD", "CornerRadius", 2, 0, 5, "Meter corner radius in reference pixels.");
        Opacity = Number("HUD", "Opacity", 1, 0.1f, 1, "Overall HUD opacity.");
        DimOpacity = Number("HUD", "InactiveOpacity", 0.8f, 0.1f, 1, "Window opacity when the marker is outside.");
        FadeIn = Number("HUD", "EntrySeconds", 0.2f, 0, 2, "Entry animation duration. Zero disables it.");
        FadeOut = Number("HUD", "ExitSeconds", 0.3f, 0, 2, "Result animation duration. Zero disables it.");
        LightTime = Number("HUD", "HighlightSeconds", 0.12f, 0, 2, "Alignment transition duration. Zero makes it instant.");
        EntryScale = Number("HUD", "EntryScale", 0.95f, 0.5f, 1, "Initial scale relative to the full HUD.");
        EntryDrift = Number("HUD", "EntryDrift", 10, -100, 100, "Initial vertical offset in reference pixels.");
        WinDrift = Number("HUD", "WinDrift", -12, -100, 100, "HUD offset after a catch. Negative moves up.");
        EscapeDrift = Number("HUD", "EscapeDrift", 18, -100, 100, "HUD offset after an escape. Negative moves up.");
        WinLift = Number("HUD", "WinLift", 8, 0, 100, "Marker lift after a catch in reference pixels.");
        EscapeDrop = Number("HUD", "EscapeDrop", 24, 0, 100, "Marker drop after an escape in reference pixels.");
        WinPulse = Number("HUD", "WinPulse", 1, 0, 3, "Extra glint scale during a catch.");
        FrameTint = Tint("Frame", "FFFFFF");
        MarkerTint = Tint("Marker", "FFFFFF");
        WindowTint = Tint("Window", "FFFFFF");
        DimTint = Tint("Inactive", "C7C4E8");
        MeterTint = Tint("Meter", "FFF2D1");
        GlowTint = Tint("Glint", "FFFFFF");

        areaColors[MapZone.PATH_OF_BONE] = Tint("Path Of Bone", "F5D6AA", "Area Colors");
        areaColors[MapZone.GREYMOOR] = Tint("Greymoor", "B3C8FA", "Area Colors");
        areaColors[MapZone.SHELLWOOD_THICKET] = Tint("Shellwood Thicket", "B1E896", "Area Colors");
        areaColors[MapZone.RED_CORAL_GORGE] = Tint("Red Coral Gorge", "FF9380", "Area Colors");
        areaColors[MapZone.CITY_OF_SONG] = Tint("City Of Song", "FFDA83", "Area Colors");
        areaColors[MapZone.THE_SLAB] = Tint("The Slab", "A5D3E6", "Area Colors");
        areaColors[MapZone.GLOOM] = Tint("Gloom", "B598F0", "Area Colors");
        areaColors[MapZone.DUSTPENS] = Tint("Dustpens", "E5B08B", "Area Colors");
        areaColors[MapZone.BELLTOWN] = Tint("Belltown", "F4C982", "Area Colors");
        areaColors[MapZone.HUNTERS_NEST] = Tint("Hunters Nest", "F3AE77", "Area Colors");
        areaColors[MapZone.BONETOWN] = Tint("Bonetown", "F8DEC0", "Area Colors");
        areaColors[MapZone.MOSS_CAVE] = Tint("Moss Cave", "8DE4AA", "Area Colors");
        areaColors[MapZone.PHARLOOM_BAY] = Tint("Pharloom Bay", "75DAFA", "Area Colors");
        areaColors[MapZone.DOCKS] = Tint("Docks", "89C4DD", "Area Colors");
        areaColors[MapZone.WILDS] = Tint("Wilds", "F6AC83", "Area Colors");
        areaColors[MapZone.WEAVER_SHRINE] = Tint("Weaver Shrine", "E1AFFA", "Area Colors");
        areaColors[MapZone.BONECHURCH] = Tint("Bonechurch", "F0DBB9", "Area Colors");
        areaColors[MapZone.MOSSTOWN] = Tint("Mosstown", "BAE884", "Area Colors");
        areaColors[MapZone.LIBRARY] = Tint("Library", "F7CA95", "Area Colors");
        areaColors[MapZone.CLOVER] = Tint("Clover", "85EDC5", "Area Colors");
        areaColors[MapZone.UNDERSTORE] = Tint("Understore", "FFA47E", "Area Colors");
        areaColors[MapZone.COG_CORE] = Tint("Cog Core", "F8AF62", "Area Colors");
        areaColors[MapZone.PEAK] = Tint("Peak", "BCEDFF", "Area Colors");
        areaColors[MapZone.DUST_MAZE] = Tint("Dust Maze", "ECAF9B", "Area Colors");
        areaColors[MapZone.WARD] = Tint("Ward", "DBB8FA", "Area Colors");
        areaColors[MapZone.HANG] = Tint("Hang", "EDC28C", "Area Colors");
        areaColors[MapZone.ARBORIUM] = Tint("Arborium", "CEE790", "Area Colors");
        areaColors[MapZone.CRADLE] = Tint("Cradle", "FAE2BD", "Area Colors");
        areaColors[MapZone.PILGRIMS_REST] = Tint("Pilgrims Rest", "F3CE92", "Area Colors");
        areaColors[MapZone.HALFWAY_HOUSE] = Tint("Halfway House", "E2BFA2", "Area Colors");
        areaColors[MapZone.JUDGE_STEPS] = Tint("Judge Steps", "F4BB74", "Area Colors");
        areaColors[MapZone.MEMORY] = Tint("Memory", "FFBBDD", "Area Colors");
        areaColors[MapZone.CRAWLSPACE] = Tint("Crawlspace", "B9C78C", "Area Colors");
        areaColors[MapZone.WISP] = Tint("Wisp", "CCA1FF", "Area Colors");
        areaColors[MapZone.SWAMP] = Tint("Swamp", "D4E479", "Area Colors");
        areaColors[MapZone.ABYSS] = Tint("Abyss", "AF9AEE", "Area Colors");
        areaColors[MapZone.AQUEDUCT] = Tint("Aqueduct", "8EE4DA", "Area Colors");
        areaColors[MapZone.SURFACE] = Tint("Surface", "FFE7AC", "Area Colors");
        areaColors[MapZone.FRONT_GATE] = Tint("Front Gate", "F9D795", "Area Colors");
        areaColors[MapZone.CORAL_CAVERNS] = Tint("Coral Caverns", "FF9EAC", "Area Colors");
        areaColors[MapZone.KELP_FOREST] = Tint("Kelp Forest", "5BE6BF", "Area Colors");
        areaColors[MapZone.BAY_FORT] = Tint("Bay Fort", "9EC2FE", "Area Colors");
        areaColors[MapZone.UNDERSEA] = Tint("Undersea", "779EFF", "Area Colors");
        Diagnostics = file.Bind("Logging", "TraceStates", true, "Log fishing state changes for troubleshooting.").Value;
    }

    internal (float HalfBar, float Gain, float Loss) Rates(SpeciesProfile profile)
    {
        float offset = ((profile?.Rating ?? 50) - 50) / 50f;
        float half = Math.Clamp(Window - WindowSpread * offset, 0.025f, 0.5f);
        float gain = Math.Max(0.001f, Gain - GainSpread * offset);
        float loss = Loss == 0 ? 0 : Math.Max(0, Loss + LossSpread * offset);
        return (half, gain / Difficulty, loss * Difficulty);
    }
}
