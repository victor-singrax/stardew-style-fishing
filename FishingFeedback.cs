using HarmonyLib;
using HutongGames.PlayMaker;
using UnityEngine;

namespace StardewStyleFishing;

public enum FishingRumble { Original, Pulses, Silent }

public sealed partial class FishingMinigame
{
    private AudioSource crossingSource;
    private AudioClip crossingClip;
    private bool wasAligned;
    private float nextClick, retryClipAt;
    private Fsm hookedLure;
    private float pulseStart, pulseLength, pulseSmall, pulseLarge;

    private void InstallFeedback(Harmony harmony)
    {
        try
        {
            harmony.Patch(AccessTools.Method(typeof(GamepadVibrationMixer), "Update"),
                postfix: new HarmonyMethod(typeof(FishingMinigame), nameof(MixFishingRumble)));
        }
        catch (System.Exception ex)
        {
            log.LogWarning($"Fishing rumble unavailable. Keeping game vibration. {ex.Message}");
        }
    }

    private void BeginFeedback()
    {
        wasAligned = Mathf.Abs(fish - bar) <= halfBar;
        nextClick = 0f;
        if (!settings.CrossingSound || settings.CrossingVolume <= 0f || crossingClip ||
            Time.unscaledTime < retryClipAt) return;
        retryClipAt = Time.unscaledTime + 15f;
        crossingClip = PerfectCatch.FindLoaded<AudioClip>("ui_option_click", "ui_change_selection_fast", "ui_simple_toggle");
        if (!crossingClip) return;
        retryClipAt = 0f;
        if (settings.Diagnostics) log.LogDebug($"Catch bar sound: {crossingClip.name}");
        if (!crossingSource)
        {
            crossingSource = gameObject.AddComponent<AudioSource>();
            crossingSource.playOnAwake = false;
            crossingSource.spatialBlend = 0f;
        }
        crossingSource.clip = crossingClip;
    }

    private void TrackCrossing(bool aligned)
    {
        if (wasAligned == aligned) return;
        wasAligned = aligned;
        if (!settings.CrossingSound || settings.CrossingVolume <= 0f || !crossingClip ||
            !crossingSource || elapsed < nextClick) return;
        nextClick = elapsed + 0.13f;
        crossingSource.ignoreListenerPause = practicing;
        crossingSource.volume = settings.CrossingVolume;
        crossingSource.pitch = aligned ? 1.17f : 0.86f;
        crossingSource.Play();
    }

    private void Pulse(float duration, float small, float large)
    {
        pulseStart = Time.unscaledTime;
        pulseLength = duration;
        pulseSmall = small;
        pulseLarge = large;
    }

    // Change only the current mix. Never stop emissions or write directly to the device.
    private static void MixFishingRumble(GamepadVibrationMixer __instance,
        ref GamepadVibrationMixer.GamepadVibrationEmission.Values ___currentValues)
    {
        var game = instance;
        if (!game || game.settings.Rumble == FishingRumble.Original || __instance.IsPaused) return;
        float age = Time.unscaledTime - game.pulseStart;
        bool pulsing = age >= 0 && age < game.pulseLength;
        if (game.fishing == null && game.hookedLure == null && !pulsing) return;
        float strength = pulsing && game.settings.Rumble == FishingRumble.Pulses
            ? VibrationManager.StrengthMultiplier * (1f - age / game.pulseLength) : 0f;
        ___currentValues.Small = strength * game.pulseSmall;
        ___currentValues.Large = strength * game.pulseLarge;
    }
}
