using System;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using HutongGames.PlayMaker;

namespace SilksongFishing;

[BepInPlugin(PluginId, "Silksong Fishing", "0.3.1")]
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

        Patch(harmony, enterState, nameof(LogFishingState), prefix: true);
        Patch(harmony, getReelbug, nameof(LogCandidate), prefix: false);
        Logger.LogInfo("Fishing diagnostics enabled.");
        gameObject.AddComponent<FishingMinigame>().Install(harmony, Logger);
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

    private static void LogCandidate(object __result)
    {
        if (__result is UnityEngine.Object reelbug && reelbug)
            log.LogInfo($"Selected reelbug: {reelbug.name}");
    }
}
