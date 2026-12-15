using System;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using HutongGames.PlayMaker;
using TeamCherry.Localization;

namespace SilksongFishing;

[BepInPlugin(PluginId, "Silksong Fishing", "0.8.3")]
[BepInDependency(Silksong.AssetHelper.AssetHelperPlugin.Id, BepInDependency.DependencyFlags.SoftDependency)]
public sealed class FishingDiagnostics : BaseUnityPlugin
{
    private const string PluginId = "local.silksongfishing.diagnostics";
    private static ManualLogSource log;

    private void Awake()
    {
        log = Logger;
        var harmony = new Harmony(PluginId);
        var enterState = AccessTools.Method(typeof(Fsm), "EnterState", new[] { typeof(FsmState) });
        var getReelbug = AccessTools.Method(
            AccessTools.TypeByName("ReelbugSource"), "GetReelbug",
            new[] { typeof(UnityEngine.GameObject) });

        FishingSettings settings;
        var saveOnSet = Config.SaveOnConfigSet;
        Config.SaveOnConfigSet = false;
        try
        {
            settings = new FishingSettings(Config);
            SpeciesProfile.Configure(Config, message => Logger.LogWarning(message));
            ConfigLayout.Save(Config);
        }
        finally
        {
            Config.SaveOnConfigSet = saveOnSet;
        }

        if (settings.ChangeLureAnywhere)
        {
            var check = AccessTools.Method(typeof(InventoryItemToolManager), "CanChangeEquips",
                new[] { typeof(ToolItemType), typeof(InventoryItemToolManager.CanChangeEquipsTypes), typeof(LocalisedString) });
            Patch(harmony, check, nameof(AllowLureSwitch), prefix: true);
        }

        if (settings.Diagnostics)
            Patch(harmony, enterState, nameof(LogFishingState), prefix: true);
        if (settings.EnableMinigame)
            Patch(harmony, getReelbug, nameof(TrackCandidate), prefix: false);
        if (settings.EnableMinigame || settings.BiteWaitMultiplier != 1f)
            gameObject.AddComponent<FishingMinigame>().Install(harmony, Logger, settings);
        if (settings.LinecasterCatalog && BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey(Silksong.AssetHelper.AssetHelperPlugin.Id))
        {
            try { gameObject.AddComponent<LinecasterCatalog>().Install(harmony, Logger); }
            catch (Exception ex) { Logger.LogError($"Catalog unavailable: {ex}"); }
        }
    }

    private void Patch(Harmony harmony, MethodInfo target, string callback, bool prefix)
    {
        if (target == null)
        {
            Logger.LogWarning($"Game method unavailable for {callback}.");
            return;
        }

        var hook = new HarmonyMethod(typeof(FishingDiagnostics), callback) { priority = Priority.Last };
        if (prefix)
            harmony.Patch(target, prefix: hook);
        else
            harmony.Patch(target, postfix: hook);

        Logger.LogInfo($"Monitoring {target.DeclaringType?.Name}.{target.Name}.");
    }

    private static bool AllowLureSwitch(LocalisedString __2, ref bool __result)
    {
        // Only the Linecaster toggle passes this localization key. The game checks
        // unlocked lures before this call and performs the toggle and UI refresh after it.
        if (__2.Key != "EQUIP_BENCH_MSG_LURES")
            return true;

        __result = true;
        return false;
    }

    private static void LogFishingState(Fsm __instance, FsmState __0)
    {
        var fsm = __instance.Name;
        var owner = __instance.Owner;
        var objectName = owner == null ? null : owner.name;

        if (IsFishingName(fsm) || IsFishingName(objectName))
            log.LogInfo($"Fishing state: {objectName} / {fsm} / {__0?.Name}");
    }

    private static bool IsFishingName(string name)
    {
        return name != null &&
            (name.IndexOf("linecast", StringComparison.OrdinalIgnoreCase) >= 0 ||
             name.IndexOf("reelbug", StringComparison.OrdinalIgnoreCase) >= 0 ||
             name.IndexOf("fishing", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    private static void TrackCandidate(UnityEngine.GameObject __0, object __result)
    {
        FishingMinigame.RememberSelection(__0, __result as Reelbug);
    }
}
