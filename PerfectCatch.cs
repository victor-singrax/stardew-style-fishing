using System.Linq;
using BepInEx.Logging;
using UnityEngine;

namespace StardewStyleFishing;

internal sealed class PerfectCatch
{
    private readonly FishingSettings settings;
    private AudioSource source;
    private readonly ManualLogSource log;
    private AudioClip reward;
    internal Font TitleFont { get; private set; }
    private float outside;
    internal bool Eligible => settings.PerfectEnabled && outside <= settings.GracePeriod + 0.000001f;

    internal PerfectCatch(GameObject host, FishingSettings options, BepInEx.Logging.ManualLogSource log)
    {
        settings = options;
        this.log = log;
        if (!settings.PerfectEnabled || !settings.PerfectSound || settings.SoundVolume <= 0f)
            return;

        source = host.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    internal static T FindLoaded<T>(params string[] names) where T : Object
    {
        var assets = Resources.FindObjectsOfTypeAll<T>();
        foreach (string name in names)
        {
            var match = assets.FirstOrDefault(asset => asset && asset.name == name);
            if (match) return match;
        }
        return null;
    }

    internal void Reset()
    {
        outside = 0;
    }

    internal void Track(bool aligned, float elapsed, float dt)
    {
        if (!Eligible) return;
        if (aligned)
        {
            outside = 0f;
            return;
        }

        // Count only the part of a frame that falls after the opening grace period.
        if (elapsed > settings.InitialGracePeriod)
            outside += Mathf.Min(dt, elapsed - settings.InitialGracePeriod);
    }

    internal void Celebrate(bool practice)
    {
        // Resolve shared assets after the game has loaded the save and its UI.
        if (settings.ShowPerfectText && !TitleFont)
        {
            TitleFont = FindLoaded<Font>("TrajanPro-Bold", "TrajanPro-Regular", "Perpetua");
            if (settings.Diagnostics) log.LogDebug($"Perfect catch font: {(TitleFont ? TitleFont.name : "UI default")}");
        }
        if (!source) return;
        if (!reward)
        {
            reward = FindLoaded<AudioClip>("shiny_item_pickup", "ui_spool_shard_fill_up",
                "ui_rosary_counter_add_end", "ui_button_confirm");
            if (settings.Diagnostics) log.LogDebug($"Perfect catch sound: {(reward ? reward.name : "unavailable")}");
        }
        if (!reward) return;
        source.ignoreListenerPause = practice;
        source.PlayOneShot(reward, settings.SoundVolume);
    }

    internal void Destroy()
    {
        if (source) Object.Destroy(source);
    }
}
