using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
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
    private const int PageSize = 6;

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
        AddSections(root, config, ConfigLayout.Optional, "Fishing", "Species", "Classic");
        root.Add(Link("Visuals", () => Category(config, "Visuals", "Perfect Catch", "HUD", "Colors", "Area Colors")));
        root.Add(Link("Advanced", () => Category(config, "Advanced", "Ratings", "Paths", "Debug", "Logging")));
        return root;
    }

    private static SimpleMenuScreen Category(ConfigFile config, string title, params string[] sections)
    {
        var screen = new SimpleMenuScreen(title);
        AddSections(screen, config, sections);
        return screen;
    }

    private static void AddSections(SimpleMenuScreen screen, ConfigFile config, params string[] sections)
    {
        foreach (string section in sections)
        {
            var entries = config.Keys.Where(key => key.Section == section).Select(key => config[key]).ToArray();
            string title = section == ConfigLayout.Optional ? "Quality of Life" : section;
            screen.Add(Link(title, () => Page(title, entries, 0)));
        }
    }

    private static TextButton Link(string title, Func<SimpleMenuScreen> create)
    {
        SimpleMenuScreen screen = null;
        var button = new TextButton(title);
        button.OnSubmit += () => MenuScreenNavigation.Show(screen ??= create());
        return button;
    }

    private static SimpleMenuScreen Page(string title, ConfigEntryBase[] entries, int offset)
    {
        int pages = (entries.Length + PageSize - 1) / PageSize;
        var screen = new SimpleMenuScreen(pages > 1 ? $"{title} ({offset / PageSize + 1}/{pages})" : title);
        foreach (var entry in entries.Skip(offset).Take(PageSize))
        {
            var type = entry.SettingType;
            var label = Regex.Replace(entry.Definition.Key, @"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", " ");
            var description = entry.Description.Description;
            if (type == typeof(bool))
            {
                AddChoice(screen, entry, label, ChoiceModels.ForBool());
                continue;
            }
            if (type.IsEnum)
            {
                AddChoice(screen, entry, label, new ListChoiceModel<object>(Enum.GetValues(type).Cast<object>().ToList()));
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
            var input = new TextInput<string>(label, model, description);
            input.InputField.SetTextWithoutNotify(entry.GetSerializedValue());
            FitDescription(input.DescriptionText);
            screen.Add(input);
        }
        if (offset + PageSize < entries.Length)
            screen.Add(Link("Next Page", () => Page(title, entries, offset + PageSize)));
        return screen;
    }
    private static void AddChoice<T>(SimpleMenuScreen screen, ConfigEntryBase entry, string label, ListChoiceModel<T> choice)
    {
        choice.SetValue((T)entry.BoxedValue);
        choice.OnValueChanged += value => { if (AtTitle()) entry.BoxedValue = value; };
        var element = new ChoiceElement<T>(label, choice, entry.Description.Description);
        FitDescription(element.DescriptionText);
        screen.Add(element);
    }

    private static void FitDescription(UnityEngine.UI.Text text)
    {
        var rect = text.rectTransform;
        rect.SetSizeWithCurrentAnchors(UnityEngine.RectTransform.Axis.Horizontal, 790f);
        rect.SetSizeWithCurrentAnchors(UnityEngine.RectTransform.Axis.Vertical, 68f);
        text.horizontalOverflow = UnityEngine.HorizontalWrapMode.Wrap;
        text.verticalOverflow = UnityEngine.VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 26;
        text.resizeTextMaxSize = 36;
    }
}
