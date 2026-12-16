using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace StardewStyleFishing;

// Fishing Helper 1.1.0 has no public guide API. Resolve the entire contract
// before replacing any option references. Never edit the player's config.
internal sealed class FishingHelperGuide
{
    internal const string Id = "local.silksong.angler";
    private readonly BaseUnityPlugin helper;
    private readonly Action<GameManager, HeroController> open;
    private readonly Action close;
    private readonly FieldInfo guideOpen;
    private readonly ConfigEntry<KeyCode> key;
    private readonly string[] names = { "master", "guideEnabled", "assist", "quick", "show", "noJunk" };
    private readonly FieldInfo[] fields;
    private readonly ConfigEntry<bool>[] original;
    internal bool Visible => helper && (bool)guideOpen.GetValue(helper);
    internal KeyCode Key => key.Value;

    internal FishingHelperGuide(BaseUnityPlugin plugin)
    {
        helper = plugin;
        var type = plugin.GetType();
        FieldInfo Field(string name) => AccessTools.Field(type, name) ?? throw new MissingFieldException(type.FullName, name);
        guideOpen = Field("guideOpen");
        if (guideOpen.FieldType != typeof(bool)) throw new InvalidOperationException("Unexpected guide state.");
        key = Field("bookKey").GetValue(plugin) as ConfigEntry<KeyCode> ?? throw new InvalidOperationException("Missing guide key.");
        open = (Action<GameManager, HeroController>)AccessTools.Method(type, "OpenGuide", new[] { typeof(GameManager), typeof(HeroController) })
            .CreateDelegate(typeof(Action<GameManager, HeroController>), plugin);
        close = (Action)AccessTools.Method(type, "CloseGuide", Type.EmptyTypes).CreateDelegate(typeof(Action), plugin);
        fields = Array.ConvertAll(names, name => Field(name));
        original = Array.ConvertAll(fields, f => f.GetValue(plugin) as ConfigEntry<bool> ?? throw new InvalidOperationException(f.Name));
        var session = new ConfigFile(Path.Combine(Paths.ConfigPath, Guid.NewGuid() + ".cfg"), false) { SaveOnConfigSet = false };
        var on = session.Bind("Guide", "Enabled", true, "");
        var off = session.Bind("Guide", "Assistance", false, "");
        try
        {
            for (int i = 0; i < fields.Length; i++)
                fields[i].SetValue(helper, i < 2 ? on : off);
        }
        catch { Restore(); throw; }
    }

    internal void Restore()
    {
        if (!helper) return;
        for (int i = 0; i < fields.Length; i++) fields[i].SetValue(helper, original[i]);
    }

    internal void Toggle(bool cancel)
    {
        if (!helper || !helper.isActiveAndEnabled) return;
        if (Visible) close();
        else if (!cancel && GameManager.SilentInstance && HeroController.UnsafeInstance)
            open(GameManager.SilentInstance, HeroController.UnsafeInstance);
    }
}
