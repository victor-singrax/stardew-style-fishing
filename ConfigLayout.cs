using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;

namespace StardewStyleFishing;

internal static class ConfigLayout
{
    internal const string Optional = "Quality of Life and Optional Features";

    private static readonly string[] Sections =
    {
        $"[{Optional}]", "[Fishing]", "[Classic]", "[Species]", "[Ratings]", "[Paths]", "[Logging]", "[Debug]", "[Feedback]", "[Perfect Catch]", "[HUD]", "[Colors]", "[Area Colors]"
    };

    private static Dictionary<ConfigDefinition, string> PendingEntries(ConfigFile config) =>
        typeof(ConfigFile).GetProperty("OrphanedEntries", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            ?.GetValue(config) as Dictionary<ConfigDefinition, string>;

    internal static void MigrateOptionalSettings(ConfigFile config)
    {
        // BepInEx keeps settings from disk that have yet to be bound here.
        var pending = PendingEntries(config);
        if (pending == null)
            return;

        pending.Remove(new ConfigDefinition("Perfect Catch", "ShowIndicator"));
        pending.Remove(new ConfigDefinition("Species", "WindowVariation"));
        pending.Remove(new ConfigDefinition("Feedback", "CrossingSound"));
        pending.Remove(new ConfigDefinition("Feedback", "CrossingVolume"));

        // Let older installations pick up the new palette once, preserving custom tints.
        void ResetDefault(string name, string previous, string section = "Area Colors")
        {
            var key = new ConfigDefinition(section, name);
            if (pending.TryGetValue(key, out var value) && value == previous)
                pending.Remove(key);
        }

        const string prefix = "## Settings file was created by plugin Stardew-Style Fishing v";
        var header = File.Exists(config.ConfigFilePath) ? File.ReadLines(config.ConfigFilePath).FirstOrDefault() : null;
        if (header != null && header.StartsWith(prefix, StringComparison.Ordinal) &&
            Version.TryParse(header.Substring(prefix.Length), out var version))
        {
            if (version < new Version(0, 13, 3)) ResetDefault("Wisp", "CCA1FF");
            if (version < new Version(0, 14, 1)) ResetDefault("Rumble", "Original", "Feedback");
        }

        if (header != null && System.Text.RegularExpressions.Regex.IsMatch(header, @"Stardew-Style Fishing v0\.9\.[0-4]$"))
        {
            ResetDefault("Path Of Bone", "F5D6AA");
            ResetDefault("Wilds", "F6AC83");
            ResetDefault("Docks", "89C4DD");
            ResetDefault("Understore", "FFA47E");
            ResetDefault("Greymoor", "B3C8FA");
            ResetDefault("City Of Song", "FFDA83");
            ResetDefault("Hang", "EDC28C");
            ResetDefault("Dustpens", "E5B08B");
            ResetDefault("Weaver Shrine", "E1AFFA");
        }

        foreach (string key in new[] { "AllReelbugsInAnyWater", "EnableMinigame",
            "LinecasterCatalog", "ChangeLureAnywhere", "BiteWaitMultiplier" })
        {
            var previous = new ConfigDefinition("Fishing", key);
            if (!pending.TryGetValue(previous, out string value))
                continue;

            var current = new ConfigDefinition(Optional, key);
            if (!pending.ContainsKey(current))
                pending.Add(current, value);
            pending.Remove(previous);
        }
    }

    internal static void RestoreDefaults(ConfigFile config)
    {
        bool autoSave = config.SaveOnConfigSet;
        config.SaveOnConfigSet = false;
        try
        {
            foreach (var key in config.Keys.ToArray())
                config[key].BoxedValue = config[key].DefaultValue;
            Save(config);
        }
        finally { config.SaveOnConfigSet = autoSave; }
    }

    // BepInEx sorts sections alphabetically on save. Keep the original keys and comments.
    internal static void Save(ConfigFile config)
    {
        // Discard obsolete settings after all supported keys have been bound.
        var pending = PendingEntries(config);
        if (pending != null)
            foreach (var entry in pending.Keys.Where(key => key.Section == "Area Colors" || key.Section == "Treasure").ToArray())
                pending.Remove(entry);

        config.Save();
        string path = config.ConfigFilePath;
        var header = new List<string>();
        var blocks = new List<List<string>>();
        var current = header;
        foreach (string line in File.ReadAllLines(path))
        {
            if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
            {
                current = new List<string>();
                blocks.Add(current);
            }
            current.Add(line);
        }

        var ordered = blocks.OrderBy(block => Array.IndexOf(Sections, block[0]));
        string temporary = path + ".tmp";
        File.WriteAllLines(temporary, header.Concat(ordered.SelectMany(block => block)));
        File.Replace(temporary, path, null);
    }
}
