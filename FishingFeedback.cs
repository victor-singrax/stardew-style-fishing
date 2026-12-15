using HarmonyLib;
using HutongGames.PlayMaker;
using UnityEngine;

namespace StardewStyleFishing;

public enum FishingRumble { Original, Pulses, Silent, OnTarget }

public sealed partial class FishingMinigame
{
    private bool OnFish => Mathf.Abs(fish - bar) <= halfBar;
    private bool UsesPulseWindow => settings.Rumble is FishingRumble.Pulses or FishingRumble.Silent;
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
        if (game.settings.Rumble == FishingRumble.OnTarget)
        {
            // Pass the native mix through unchanged on target, including reduced or disabled rumble.
            if (game.fishing != null && !game.OnFish) ___currentValues = default;
            return;
        }
        float age = Time.unscaledTime - game.pulseStart;
        bool pulsing = age >= 0 && age < game.pulseLength;
        if (game.fishing == null && game.hookedLure == null && !pulsing) return;
        float strength = pulsing && game.settings.Rumble == FishingRumble.Pulses
            ? VibrationManager.StrengthMultiplier * (1f - age / game.pulseLength) : 0f;
        ___currentValues.Small = strength * game.pulseSmall;
        ___currentValues.Large = strength * game.pulseLarge;
    }
}
