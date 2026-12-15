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

    internal (Color Window, Color Track) GetHudColors(ReelbugGroup water)
    {
        if (theme == HudTheme.Area)
        {
            var manager = GameManager.SilentInstance;
            if (!manager || !manager.gameMap)
                return (WindowTint, Color.clear);

            var zone = manager.gameMap.GetCurrentMapZone();
            if (zone == MapZone.AQUEDUCT)
            {
                if (!water)
                    water = GlobalSettings.Reelbugs.GetGroupForMapZone(zone);
                if (water && water.name.StartsWith("Swamp", StringComparison.OrdinalIgnoreCase))
                    zone = MapZone.SWAMP;
            }
            if (areaColors.TryGetValue(zone, out var accent))
                return AreaPalette(accent);
        }
        return (WindowTint, Color.clear);
    }

    internal (Color Window, Color Track) AreaPalette(Color accent)
    {
        Color.RGBToHSV(accent, out var hue, out var saturation, out var value);
        var track = Color.HSVToRGB(hue, Mathf.Min(1f, saturation * 1.85f), value);
        track.a = 0.18f;
        return (WindowTint * accent, track);
    }

    internal readonly bool SkipJunkMinigame, RemoveJunk, FishDirectToInventory;
    internal readonly bool AutoHook, ShowReelbugIcon;
    internal readonly bool LureIcons;
    internal readonly bool LureMeterEffects;
    internal readonly Color LavaMeter, LifebloodMeter;
    internal readonly bool EnableMinigame;
    internal readonly bool AllReelbugsInAnyWater;
    internal readonly bool PreferUncaughtReelbugs;
    internal readonly FishingMode Mode;
    internal readonly FishMovement Movement;
    internal readonly BarPhysics Physics;
    internal readonly float RiseAcceleration, Gravity, MaxRiseSpeed, MaxFallSpeed, BounceStrength;
    internal readonly bool LinecasterCatalog;
    internal readonly bool ChangeLureAnywhere;
    internal readonly float BiteWaitMultiplier;
    internal readonly float Start, Difficulty, Rise, Fall, MovementSpeed, BarStart;
    internal readonly float Gain, Loss, Window, GainSpread, LossSpread;
    internal readonly float Amplitude, Frequency, Ripple, RippleFrequency;
    internal readonly float Scale, Horizontal, Vertical, IconScale, Glow, Radius;
    internal readonly float FadeIn, FadeOut, LightTime, DimOpacity, Opacity;
    internal readonly float EntryScale, EntryDrift, WinDrift, EscapeDrift, WinLift, EscapeDrop, WinPulse;
    internal readonly Color FrameTint, MarkerTint, WindowTint, DimTint, MeterTint, GlowTint;
    internal readonly bool CrossingSound;
    internal readonly float CrossingVolume;
    internal readonly FishingRumble Rumble;
    internal readonly bool Diagnostics;
    internal readonly bool PracticeMode;
    internal readonly bool PerfectEnabled, ShowPerfectText, PerfectParticles, PerfectSound;
    internal readonly float InitialGracePeriod, GracePeriod, SoundVolume;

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
        SkipJunkMinigame = file.Bind(ConfigLayout.Optional, "SkipJunkMinigame", true,
            "Reel in junk with the normal pull input and skip the minigame. Requires EnableMinigame.").Value;
        RemoveJunk = file.Bind(ConfigLayout.Optional, "RemoveJunk", false,
            "Exclude junk from fishing rolls.").Value;
        FishDirectToInventory = file.Bind(ConfigLayout.Optional, "FishDirectToInventory", false,
            "Send successfully caught fish straight to the inventory, skipping the normal retrieval.").Value;
        AutoHook = file.Bind(ConfigLayout.Optional, "AutoHook", false,
            "Start the minigame automatically on a real bite. You still need to reel in the fish. Requires EnableMinigame.").Value;
        ShowReelbugIcon = file.Bind(ConfigLayout.Optional, "ShowReelbugIcon", false,
            "Show the hooked species using its in-game collection icon. Overrides LureIcons. Uses the usual marker only when the species icon is unavailable.").Value;
        Mode = file.Bind("Fishing", "Mode", FishingMode.Species,
            "Species uses individual movements and difficulty. Classic shares a single pattern.").Value;
        LinecasterCatalog = file.Bind(ConfigLayout.Optional, "LinecasterCatalog", true,
            "Highlight the Linecaster tool in the inventory, then press Pause (Start on most controllers) or F6 to open the mansion reelbug catalog. Requires AssetHelper.").Value;
        ChangeLureAnywhere = file.Bind(ConfigLayout.Optional, "ChangeLureAnywhere", true,
            "Switch between unlocked Linecaster lures in the inventory without resting at a bench.").Value;
        BiteWaitMultiplier = Number(ConfigLayout.Optional, "BiteWaitMultiplier", 1, 0, 10,
            "Scales the initial wait in water. 1 keeps the original timing, 0.5 halves it, 2 doubles it. Nibbles and the hook reaction window keep their original timing.");
        Movement = file.Bind("Fishing", "FishMovement", FishMovement.Dynamic,
            "Species mode: Dynamic varies targets and pauses per cast. Fixed repeats the original path.").Value;
        Physics = file.Bind("Fishing", "BarPhysics", BarPhysics.Inertia,
            "Inertia adds acceleration and bottom bounce. Classic changes direction instantly.").Value;
        Start = Number("Fishing", "StartingProgress", 30, 1, 99, "Initial catch meter percentage.") / 100;
        Difficulty = Number("Fishing", "DifficultyMultiplier", 1, 0.05f, 10,
            "Gain is divided by this number and loss is multiplied by it. Use 0.75 for easier, 1 for standard, 1.25 for harder.");
        Gain = Number("Fishing", "GainPerSecond", 25, 0.1f, 100, "Base percentage points gained per second.") / 100;
        Loss = Number("Fishing", "LossPerSecond", 23, 0, 100, "Base percentage points lost per second. Zero disables loss.") / 100;
        Window = Number("Fishing", "CatchWindow", 30, 5, 100, "Base window height as a percentage of the track.") / 200;
        RiseAcceleration = Number("Fishing", "RiseAcceleration", 340, 10, 2000,
            "Inertia upward acceleration in track percent per second squared.") / 100;
        Gravity = Number("Fishing", "Gravity", 320, 10, 2000,
            "Inertia downward acceleration in track percent per second squared.") / 100;
        MaxRiseSpeed = Number("Fishing", "MaxRiseSpeed", 125, 1, 500,
            "Inertia upward speed limit in track percent per second.") / 100;
        MaxFallSpeed = Number("Fishing", "MaxFallSpeed", 155, 1, 500,
            "Inertia downward speed limit in track percent per second.") / 100;
        BounceStrength = Number("Fishing", "BounceStrength", 0.48f, 0, 1,
            "Fraction of impact speed kept on a bottom bounce. Zero disables bouncing.");
        Rise = Number("Fishing", "RiseSpeed", 65, 1, 500, "Classic bar speed in track percent per second while holding the button.") / 100;
        Fall = Number("Fishing", "FallSpeed", 52, 1, 500, "Classic bar speed in track percent per second while released.") / 100;
        BarStart = Number("Fishing", "StartingHeight", 50, 0, 100, "Initial player window center, measured from the bottom.") / 100;
        MovementSpeed = Number("Fishing", "FishSpeed", 1, 0.05f, 5, "Movement speed multiplier for both modes.");

        GainSpread = Number("Species", "GainVariation", 7, 0, 100, "Gain adjustment at rating 0 in points per second. Rating 100 uses half in reverse.") / 100;
        LossSpread = Number("Species", "LossVariation", 3, 0, 100, "Loss adjustment at rating 0 in points per second. Rating 100 uses half in reverse.") / 100;
        Amplitude = Number("Classic", "MainAmplitude", 23, 0, 50, "Main wave amplitude in track percent.") / 100;
        Frequency = Number("Classic", "MainFrequency", 1.65f, 0, 20, "Main wave speed in radians per second.");
        Ripple = Number("Classic", "RippleAmplitude", 12, 0, 50, "Secondary wave amplitude in track percent.") / 100;
        RippleFrequency = Number("Classic", "RippleFrequency", 3.2f, 0, 20, "Secondary wave speed in radians per second.");

        const string perfect = "Perfect Catch";
        PerfectEnabled = file.Bind(perfect, "Enabled", true, "Celebrate perfect catches in fishing and practice.").Value;
        InitialGracePeriod = Number(perfect, "InitialGracePeriod", 0.5f, 0f, 5f, "Ignore misses during these opening seconds when judging a perfect catch.");
        GracePeriod = Number(perfect, "GracePeriod", 0.15f, 0f, 5f, "Maximum seconds per uninterrupted miss. Returning within this time resets the timer. Longer misses permanently break Perfect for this catch.");
        ShowPerfectText = file.Bind(perfect, "ShowText", true, "Show Perfect! above the HUD on a perfect catch.").Value;
        PerfectParticles = file.Bind(perfect, "Particles", true, "Show silk sparks on a perfect catch.").Value;
        PerfectSound = file.Bind(perfect, "Sound", true, "Play a native item pickup sound on a perfect catch.").Value;
        SoundVolume = Number(perfect, "SoundVolume", 0.7f, 0f, 1f, "Perfect catch sound volume.");

        theme = file.Bind("HUD", "Theme", HudTheme.Area,
            "Area uses the current map zone for the track and catch window. Classic uses the same Colors settings everywhere.").Value;
        Scale = Number("HUD", "Scale", 1, 0.4f, 1.9f, "Overall HUD scale.");
        Horizontal = Number("HUD", "CenterX", 50, 0, 100, "Track center as a percentage of screen width.") / 100;
        Vertical = Number("HUD", "CenterY", 50, 0, 100, "Track center as a percentage of screen height.") / 100;
        IconScale = Number("HUD", "IconScale", 1, 0.4f, 1.25f, "Reelbug marker scale.");
        LureIcons = file.Bind("HUD", "LureIcons", true,
            "Match the fish icon to the equipped lure. Disable to use the classic icon for all lures.").Value;
        LureMeterEffects = file.Bind("HUD", "LureMeterEffects", true,
            "Animate the progress meter for Lava and Lifeblood lures in both HUD themes. Disable to use the classic meter for every lure.").Value;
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
        LavaMeter = Tint("LavaMeter", "FF450B");
        LifebloodMeter = Tint("LifebloodMeter", "087AFF");
        MeterTint = Tint("Meter", "FFF2D1");
        GlowTint = Tint("Glint", "FFFFFF");

        areaColors[MapZone.PATH_OF_BONE] = Tint("Path Of Bone", "FF674D", "Area Colors");
        areaColors[MapZone.GREYMOOR] = Tint("Greymoor", "A3ADB6", "Area Colors");
        areaColors[MapZone.SHELLWOOD_THICKET] = Tint("Shellwood Thicket", "B1E896", "Area Colors");
        areaColors[MapZone.CITY_OF_SONG] = Tint("City Of Song", "FFDE42", "Area Colors");
        areaColors[MapZone.THE_SLAB] = Tint("The Slab", "A5D3E6", "Area Colors");
        areaColors[MapZone.DUSTPENS] = Tint("Dustpens", "D4E479", "Area Colors");
        areaColors[MapZone.MOSS_CAVE] = Tint("Moss Cave", "8DE4AA", "Area Colors");
        areaColors[MapZone.DOCKS] = Tint("Docks", "FF3929", "Area Colors");
        areaColors[MapZone.WILDS] = Tint("Wilds", "FF674D", "Area Colors");
        areaColors[MapZone.WEAVER_SHRINE] = Tint("Weaver Shrine", "8DE4AA", "Area Colors");
        areaColors[MapZone.UNDERSTORE] = Tint("Understore", "FF5135", "Area Colors");
        areaColors[MapZone.PEAK] = Tint("Peak", "BCEDFF", "Area Colors");
        areaColors[MapZone.HANG] = Tint("Hang", "FFDE42", "Area Colors");
        areaColors[MapZone.ARBORIUM] = Tint("Arborium", "CEE790", "Area Colors");
        areaColors[MapZone.CRAWLSPACE] = Tint("Crawlspace", "B9C78C", "Area Colors");
        areaColors[MapZone.WISP] = Tint("Wisp", "CCA1FF", "Area Colors");
        areaColors[MapZone.SWAMP] = Tint("Swamp", "D4E479", "Area Colors");
        areaColors[MapZone.AQUEDUCT] = Tint("Aqueduct", "8EE4DA", "Area Colors");
        areaColors[MapZone.KELP_FOREST] = Tint("Kelp Forest", "5BE6BF", "Area Colors");
        CrossingSound = file.Bind("Feedback", "CrossingSound", true,
            "Play a short click when the fish enters or leaves the catch bar.").Value;
        CrossingVolume = Number("Feedback", "CrossingVolume", 0.18f, 0f, 1f, "Volume of the catch bar clicks.");
        Rumble = file.Bind("Feedback", "Rumble", FishingRumble.Original,
            "Keep game vibration, pulse on bite and result, or mute during the minigame.").Value;
        PracticeMode = file.Bind("Debug", "PracticeMode", false,
            "Press F8 while paused in a save to test a species and rating without fishing or earning catches.").Value;
        Diagnostics = file.Bind("Logging", "TraceStates", false, "Log fishing state changes for troubleshooting.").Value;
    }

    internal (float HalfBar, float Gain, float Loss) Rates(SpeciesProfile profile)
    {
        float offset = ((profile?.Rating ?? 50) - 50) / 50f;
        if (offset > 0f) offset *= 0.5f;
        float gain = Math.Max(0.001f, Gain - GainSpread * offset);
        float loss = Loss == 0 ? 0 : Math.Max(0, Loss + LossSpread * offset);
        return (Window, gain / Difficulty, loss * Difficulty);
    }
}
