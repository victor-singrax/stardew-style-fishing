using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Silksong.ModMenu;
using Silksong.ModMenu.Elements;
using Silksong.ModMenu.Models;
using Silksong.ModMenu.Screens;

namespace StardewStyleFishing;

internal sealed class ModMenuIgnoreAttribute : Attribute { }

internal static class FishingConfigMenu
{
    internal const string PluginId = "org.silksong-modding.modmenu";
    private const string Title = "Stardew-Style Fishing";
    private const int PageSize = 10;

    internal static void Register(ConfigFile config)
    {
        Registry.AddModMenu(Title, () =>
        {
            SimpleMenuScreen root = null;
            var button = new TextButton(Title, "Edit these settings from the main menu.");
            button.OnSubmit += () =>
            {
                if (!AtTitle()) return;
                MenuScreenNavigation.Show(root ??= CreateRoot(config));
                UnityEngine.Debug.Log("Stardew-Style Fishing configuration opened from the main menu.");
            };
            return button;
        });
    }

    private static bool AtTitle()
    {
        var manager = GameManager.SilentInstance;
        return manager && manager.IsMenuScene();
    }

    private static SimpleMenuScreen CreateRoot(ConfigFile config)
    {
        var root = new SimpleMenuScreen(Title);
        root.Add(new TextLabel("Settings apply when you enter a save."));
        foreach (var group in config.Keys.GroupBy(key => key.Section))
        {
            var entries = group.Select(key => config[key]).ToArray();
            root.Add(Link(group.Key, () => Section(group.Key, entries)));
        }
        return root;
    }

    private static SimpleMenuScreen Section(string section, ConfigEntryBase[] entries)
    {
        if (entries.Length <= PageSize)
            return Page(section, entries);

        var screen = new SimpleMenuScreen(section);
        for (int i = 0; i < entries.Length; i += PageSize)
        {
            var page = entries.Skip(i).Take(PageSize).ToArray();
            string title = $"{section} ({i / PageSize + 1})";
            screen.Add(Link(title, () => Page(title, page)));
        }
        return screen;
    }

    private static TextButton Link(string title, Func<SimpleMenuScreen> create)
    {
        SimpleMenuScreen screen = null;
        var button = new TextButton(title);
        button.OnSubmit += () => MenuScreenNavigation.Show(screen ??= create());
        return button;
    }

    private static SimpleMenuScreen Page(string title, IEnumerable<ConfigEntryBase> entries)
    {
        var screen = new SimpleMenuScreen(title);
        foreach (var entry in entries)
        {
            var type = entry.SettingType;
            var label = entry.Definition.Key;
            var description = entry.Description.Description;
            if (type == typeof(bool) || type.IsEnum)
            {
                var values = type == typeof(bool) ? new List<object> { false, true } :
                    Enum.GetValues(type).Cast<object>().ToList();
                var choice = new ListChoiceModel<object>(values);
                choice.SetValue(entry.BoxedValue);
                choice.OnValueChanged += value => { if (AtTitle()) entry.BoxedValue = value; };
                screen.Add(new ChoiceElement<object>(label, choice, description));
                continue;
            }

            var model = new ParserTextModel<string>(
                (string input, out string value) =>
                {
                    value = input;
                    if (type == typeof(string))
                    {
                        if (entry.Definition.Section == "Paths")
                            return SpeciesProfile.TryParsePath(input, out _);
                        var hex = input.Trim().TrimStart('#');
                        return hex.Length == 6 && hex.All(Uri.IsHexDigit);
                    }
                    try
                    {
                        var parsed = TomlTypeConverter.ConvertToValue(input, type);
                        return !(parsed is float number && (float.IsNaN(number) || float.IsInfinity(number))) &&
                            (entry.Description.AcceptableValues?.IsValid(parsed) ?? true);
                    }
                    catch (Exception)
                    {
                        return false;
                    }
                },
                (string value, out string text) => { text = value; return true; },
                entry.GetSerializedValue());
            model.OnValueChanged += value => { if (AtTitle()) entry.SetSerializedValue(value); };
            screen.Add(new TextInput<string>(label, model, description));
        }
        return screen;
    }
}
