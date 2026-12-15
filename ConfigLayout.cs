using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;

namespace SilksongFishing;

internal static class ConfigLayout
{
    private static readonly string[] Sections =
    {
        "[Fishing]", "[Classic]", "[Species]", "[Ratings]", "[Paths]", "[Logging]", "[HUD]", "[Colors]"
    };

    // BepInEx sorts sections alphabetically on save. Keep the original keys and comments.
    internal static void Save(ConfigFile config)
    {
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
