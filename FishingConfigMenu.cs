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
            bool portuguese = false;
            var button = new TextButton(Title, FishingMenuPortuguese.Text("Edit these settings from the main menu."));
            button.OnSubmit += () =>
            {
                if (!AtTitle()) return;
                bool currentPortuguese = FishingMenuPortuguese.Active;
                if (root == null || portuguese != currentPortuguese)
                {
                    root = CreateRoot(config);
                    portuguese = currentPortuguese;
                }
                MenuScreenNavigation.Show(root);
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
        root.Add(new TextLabel(FishingMenuPortuguese.Text("Settings apply when you enter a save.")));
        AddSections(root, config, ConfigLayout.Optional, "Fishing", "Species", "Classic");
        root.Add(Link("Visuals", () => Category(config, "Visuals", "Perfect Catch", "HUD", "Colors", "Area Colors")));
        root.Add(Link("Advanced", () => Category(config, "Advanced", "Feedback", "Ratings", "Debug", "Logging")));
        return root;
    }

    private static SimpleMenuScreen Category(ConfigFile config, string title, params string[] sections)
    {
        var screen = new SimpleMenuScreen(FishingMenuPortuguese.Text(title));
        AddSections(screen, config, sections);
        if (title == "Visuals")
            screen.Add(Link("Color Preview", () => PreviewMenu(config)));
        if (title == "Advanced")
        {
            screen.Add(Link("Reset Category", () => ResetMenu(config, true)));
            screen.Add(Link("Restore Defaults", () => ResetMenu(config, false)));
        }
        return screen;
    }

    private static SimpleMenuScreen PreviewMenu(ConfigFile config)
    {
        var screen = new SimpleMenuScreen(FishingMenuPortuguese.Text("Color Preview"));
        var areas = config.Keys.Where(k => k.Section == "Area Colors").Select(k => k.Key).Prepend("Classic");
        var model = ChoiceModels.ForLocalizedValues(areas.Select(key => (key, LocalizedText.Raw(
            key == "Classic" ? FishingMenuPortuguese.Text("Classic") :
            FishingMenuPortuguese.Entry("Area Colors", key, key, "").Label))));
        model.SetValue("Classic");
        var choice = new ChoiceElement<string>(FishingMenuPortuguese.Text("Area"), model,
            FishingMenuPortuguese.Text("Common, Lava and Lifeblood lures from left to right."));
        FitDescription(choice.DescriptionText);
        screen.Add(choice);
        screen.OnShow += _ => FishingMinigame.PreviewArea(config, model.GetValue());
        screen.OnHide += _ => FishingMinigame.PreviewArea(null, "");
        model.OnValueChanged += key => FishingMinigame.PreviewArea(config, key);
        return screen;
    }

    private static SimpleMenuScreen ResetMenu(ConfigFile config, bool bySection)
    {
        var screen = new SimpleMenuScreen(FishingMenuPortuguese.Text(bySection ? "Reset Category" : "Restore Defaults"));
        ListChoiceModel<string> section = null;
        if (bySection)
        {
            var sections = config.Keys.Select(k => k.Section).Distinct().Where(name => name != "Paths");
            section = ChoiceModels.ForLocalizedValues(sections.Select(name => (name,
                LocalizedText.Raw(FishingMenuPortuguese.Text(name == ConfigLayout.Optional ? "Quality of Life" : name)))));
            section.SetValue(ConfigLayout.Optional);
            var choice = new ChoiceElement<string>(FishingMenuPortuguese.Text("Category"), section,
                FishingMenuPortuguese.Text("Reset only this category across all saves."));
            FitDescription(choice.DescriptionText);
            screen.Add(choice);
        }
        else screen.Add(new TextLabel(FishingMenuPortuguese.Text("Reset all fishing settings for every save?")));
        var cancel = new TextButton(FishingMenuPortuguese.Text("Cancel"));
        cancel.OnSubmit += () => MenuScreenNavigation.GoBack(1);
        screen.Add(cancel);
        var confirm = new TextButton(FishingMenuPortuguese.Text(bySection ? "Confirm Reset" : "Reset All Settings"));
        confirm.OnSubmit += () =>
        {
            if (!AtTitle()) return;
            var selected = section?.GetValue();
            if (bySection && string.IsNullOrEmpty(selected)) return;
            ConfigLayout.RestoreDefaults(config, selected);
            MenuScreenNavigation.GoBack(1);
        };
        screen.Add(confirm);
        return screen;
    }

    private static void AddSections(SimpleMenuScreen screen, ConfigFile config, params string[] sections)
    {
        foreach (string section in sections)
        {
            var sectionEntries = config.Keys.Where(key => key.Section == section).Select(key => config[key]);
            if (section == ConfigLayout.Optional)
                sectionEntries = sectionEntries.OrderByDescending(entry => entry.DefaultValue is true);
            var entries = sectionEntries.ToArray();
            string title = section == ConfigLayout.Optional ? "Quality of Life" : section;
            screen.Add(Link(title, () => entries.Length > PageSize * 3
                ? PageIndex(title, entries) : Page(title, entries, 0)));
        }
    }

    // Group long lists into pairs of pages so Back never has to unwind ten screens.
    private static SimpleMenuScreen PageIndex(string title, ConfigEntryBase[] entries)
    {
        var screen = new SimpleMenuScreen(FishingMenuPortuguese.Text(title));
        for (int i = 0; i < entries.Length; i += 2 * PageSize)
        {
            int start = i;
            int end = Math.Min(i + 2 * PageSize, entries.Length);
            string NameAt(int index)
            {
                var key = entries[index].Definition.Key;
                return FishingMenuPortuguese.Entry(entries[index].Definition.Section, key, key, "").Label;
            }
            string range = $"{NameAt(start)} - {NameAt(end - 1)}";
            screen.Add(Link(range, () => Page(title, entries, start)));
        }
        return screen;
    }

    private static TextButton Link(string title, Func<SimpleMenuScreen> create)
    {
        SimpleMenuScreen screen = null;
        var button = new TextButton(FishingMenuPortuguese.Text(title));
        button.OnSubmit += () => MenuScreenNavigation.Show(screen ??= create());
        return button;
    }

    private static SimpleMenuScreen Page(string title, ConfigEntryBase[] entries, int offset)
    {
        title = FishingMenuPortuguese.Text(title);
        int pages = (entries.Length + PageSize - 1) / PageSize;
        var screen = new SimpleMenuScreen(pages > 1 ? $"{title} ({offset / PageSize + 1}/{pages})" : title);
        foreach (var entry in entries.Skip(offset).Take(PageSize))
        {
            var type = entry.SettingType;
            var label = Regex.Replace(entry.Definition.Key, @"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", " ");
            var description = entry.Description.Description;
            (label, description) = FishingMenuPortuguese.Entry(entry.Definition.Section, entry.Definition.Key, label, description);
            if (entry.Definition.Section == "Ratings")
            {
                AddChoice(screen, entry, label, description, ChoiceModels.ForValues(Enumerable.Range(0, 101).ToList()));
                continue;
            }
            if (type == typeof(bool))
            {
                AddChoice(screen, entry, label, description, ChoiceModels.ForBool());
                continue;
            }
            if (type.IsEnum)
            {
                var values = Enum.GetValues(type).Cast<object>()
                    .Select(value => (value, LocalizedText.Raw(FishingMenuPortuguese.Text(value.ToString()))));
                AddChoice(screen, entry, label, description, ChoiceModels.ForLocalizedValues(values));
                continue;
            }

            var model = new ParserTextModel<string>(
                (string input, out string value) =>
                {
                    value = input;
                    if (type == typeof(string))
                    {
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
            var input = new TextInput<string>(label, model, WithDefault(description, TomlTypeConverter.ConvertToString(entry.DefaultValue, type)));
            void Refresh()
            {
                var saved = entry.GetSerializedValue();
                model.SetTextValue(saved);
                input.InputField.SetTextWithoutNotify(saved);
            }
            Refresh();
            screen.OnShow += _ => Refresh();
            input.InputField.onEndEdit.AddListener(value =>
            {
                model.SetTextValue(value);
                if (AtTitle() && model.IsTextValid && value != entry.GetSerializedValue())
                    entry.SetSerializedValue(value);
                Refresh();
            });
            FitDescription(input.DescriptionText);
            screen.Add(input);
        }
        if (offset + PageSize < entries.Length && (pages <= 3 || offset % (2 * PageSize) == 0))
            screen.Add(Link("Next Page", () => Page(title, entries, offset + PageSize)));
        return screen;
    }
    private static void AddChoice<T>(SimpleMenuScreen screen, ConfigEntryBase entry, string label, string description, ListChoiceModel<T> choice)
    {
        choice.SetValue((T)entry.DefaultValue);
        description = WithDefault(description, choice.DisplayString().Localized);
        choice.SetValue((T)entry.BoxedValue);
        choice.OnValueChanged += value => { if (AtTitle() && !Equals(value, entry.BoxedValue)) entry.BoxedValue = value; };
        var element = new ChoiceElement<T>(label, choice, description);
        screen.OnShow += _ => choice.SetValue((T)entry.BoxedValue);
        FitDescription(element.DescriptionText);
        screen.Add(element);
    }

    private static string WithDefault(string description, string value)
    {
        string prefix = FishingMenuPortuguese.Active ? "Padrão:" : "Default:";
        return $"{description} {prefix} {value}".TrimStart();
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
