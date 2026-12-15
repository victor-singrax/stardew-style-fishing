using System;
using System.Reflection;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using HutongGames.PlayMaker;
using TeamCherry.Localization;

namespace StardewStyleFishing;

[BepInPlugin(PluginId, "Stardew-Style Fishing", "0.9.17")]
[BepInDependency(Silksong.AssetHelper.AssetHelperPlugin.Id, BepInDependency.DependencyFlags.SoftDependency)]
public sealed class FishingDiagnostics : BaseUnityPlugin
{
    private const string PluginId = "StardewStyleFishing";
    private static ManualLogSource log;
    private static bool preferUncaughtReelbugs, removeJunk;
    private static Func<ReelbugSource, UnityEngine.GameObject, bool> isNearEdge;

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
            var legacyConfig = Path.Combine(Paths.ConfigPath, "local.silksongfishing.diagnostics.cfg");
            if (!File.Exists(Config.ConfigFilePath) && File.Exists(legacyConfig))
            {
                File.Copy(legacyConfig, Config.ConfigFilePath);
                Config.Reload();
            }
            ConfigLayout.MigrateOptionalSettings(Config);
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
            var setDisplay = AccessTools.Method(typeof(InventoryItemToolManager), "SetDisplay",
                new[] { typeof(InventoryItemSelectable) });
            Patch(harmony, setDisplay, nameof(BrightenLurePrompt), prefix: false);
        }

        if (settings.Diagnostics)
            Patch(harmony, enterState, nameof(LogFishingState), prefix: true);
        preferUncaughtReelbugs = settings.PreferUncaughtReelbugs;
        removeJunk = settings.RemoveJunk;
        if (removeJunk || (preferUncaughtReelbugs && !settings.AllReelbugsInAnyWater))
            harmony.Patch(AccessTools.Method(typeof(ReelbugGroup), "GetReelbug"),
                transpiler: new HarmonyMethod(typeof(FishingDiagnostics), nameof(PreferUncaughtInLocalRoll)));
        if (removeJunk)
            harmony.Patch(AccessTools.Method(typeof(ReelbugGroup), "GetReelbug"),
                postfix: new HarmonyMethod(typeof(FishingDiagnostics), nameof(RejectJunk)));
        if (settings.AllReelbugsInAnyWater)
        {
            isNearEdge = (Func<ReelbugSource, UnityEngine.GameObject, bool>)AccessTools
                .Method(typeof(ReelbugSource), "GetIsNearEdge")
                .CreateDelegate(typeof(Func<ReelbugSource, UnityEngine.GameObject, bool>));
            harmony.Patch(getReelbug,
                prefix: new HarmonyMethod(typeof(FishingDiagnostics), nameof(BeforeReelbugRoll)),
                postfix: new HarmonyMethod(typeof(FishingDiagnostics), nameof(UseGlobalReelbugPool)) { priority = Priority.First });
        }
        if (settings.EnableMinigame)
            Patch(harmony, getReelbug, nameof(TrackCandidate), prefix: false);
        if (settings.EnableMinigame || settings.FishDirectToInventory || settings.PracticeMode || settings.BiteWaitMultiplier != 1f)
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

    private static void BrightenLurePrompt(InventoryItemSelectable __0, bool ___showCustomTogglePrompt,
        TeamCherry.NestedFadeGroup.NestedFadeGroupBase ___customTogglePrompt)
    {
        if (___showCustomTogglePrompt && ___customTogglePrompt &&
            __0 is InventoryItemToolBase tool && tool.ItemData is ToolItem item && item &&
            item.ToggleBenchMsgOverride.Key == "EQUIP_BENCH_MSG_LURES" && item.CanToggle)
            ___customTogglePrompt.AlphaSelf = 1f;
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

    private static void BeforeReelbugRoll(bool ___caughtReelbugPersistent, out bool __state)
    {
        __state = ___caughtReelbugPersistent;
    }

    private static void UseGlobalReelbugPool(ReelbugSource __instance, UnityEngine.GameObject __0,
        bool ___caughtReelbugPersistent, bool __state, ref Reelbug __result)
    {
        // Leave one-off catches and casts at the water's edge to the game.
        if ((!__state && ___caughtReelbugPersistent) || !__instance.CanCatchReelbug ||
            !__0 || isNearEdge(__instance, __0))
            return;

        var pool = GlobalSettings.Reelbugs.GetAllReelbugs()?
            .Where(fish => fish && fish.GetCollectibleReelbug()).Distinct().ToArray();
        if (pool == null || pool.Length == 0)
            return;

        if (preferUncaughtReelbugs)
        {
            var uncaught = pool.Where(IsUncaught).ToArray();
            if (uncaught.Length > 0)
                pool = uncaught;
        }
        __result = pool[UnityEngine.Random.Range(0, pool.Length)];
    }

    internal static bool IsJunk(Reelbug fish) =>
        fish && !fish.GetCollectibleItem() &&
        fish.name.StartsWith("Junk", StringComparison.OrdinalIgnoreCase) &&
        !fish.name.Equals("Junk Shakra Master Bead", StringComparison.OrdinalIgnoreCase);

    private static void RejectJunk(ref Reelbug __result)
    {
        if (IsJunk(__result))
            __result = null;
    }

    private static bool IsUncaught(Reelbug fish)
    {
        var item = fish ? fish.GetCollectibleReelbug() : null;
        return item && item.CollectedAmount == 0 && !item.IsVisibleInCollection();
    }

    private static IEnumerable<CodeInstruction> PreferUncaughtInLocalRoll(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        int roll = code.FindIndex(instruction => instruction.opcode == OpCodes.Call &&
            instruction.operand is MethodInfo method && method.DeclaringType == typeof(Probability) &&
            method.Name == nameof(Probability.GetRandomItemByProbability));
        if (roll <= 0 || code[roll - 1].opcode != OpCodes.Ldnull)
        {
            log.LogWarning("Could not locate the local reelbug roll. Keeping vanilla selection.");
            return code;
        }

        // The final arguments are the calculated weights and a null filter.
        code[roll - 1].opcode = OpCodes.Ldarg_0;
        code.InsertRange(roll, new[]
        {
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(FishingDiagnostics), nameof(GetUncaughtWeights))),
            new CodeInstruction(OpCodes.Ldnull)
        });
        return code;
    }

    private static float[] GetUncaughtWeights(float[] weights, ReelbugGroup group)
    {
        var entries = Traverse.Create(group).Field("reelbugGroup").GetValue<Array>();
        if (entries == null || weights == null || entries.Length != weights.Length)
            return weights;

        if (removeJunk)
            weights = (float[])weights.Clone();

        float[] uncaughtWeights = null;
        for (int i = 0; i < entries.Length; i++)
        {
            var fish = Traverse.Create(entries.GetValue(i)).Field("Reelbug").GetValue<Reelbug>();
            if (removeJunk && IsJunk(fish))
                weights[i] = 0f;
            if (!preferUncaughtReelbugs || weights[i] <= 0f || !IsUncaught(fish))
                continue;

            uncaughtWeights ??= new float[weights.Length];
            uncaughtWeights[i] = weights[i];
        }
        return uncaughtWeights ?? weights;
    }

    private static void TrackCandidate(UnityEngine.GameObject __0, object __result, ReelbugGroup ___reelbugGroup)
    {
        FishingMinigame.RememberSelection(__0, __result as Reelbug, ___reelbugGroup);
    }
}
