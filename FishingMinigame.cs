using BepInEx.Logging;
using HarmonyLib;
using HutongGames.PlayMaker;
using UnityEngine;

namespace SilksongFishing;

public sealed class FishingMinigame : MonoBehaviour
{
    private const string MinigameState = "Silksong Fishing Minigame";
    private const float HalfBar = 0.15f;
    private static FishingMinigame instance;
    private static readonly AccessTools.FieldRef<InputHandler, HeroActions> InputActions =
        AccessTools.FieldRefAccess<InputHandler, HeroActions>("inputActions");

    private static readonly System.Action<Fsm, FsmState> SetActiveState =
        (System.Action<Fsm, FsmState>)AccessTools.PropertySetter(typeof(Fsm), "ActiveState")
            .CreateDelegate(typeof(System.Action<Fsm, FsmState>));

    private ManualLogSource log;
    private Fsm fishing;
    private float elapsed;
    private float bar;
    private float fish;
    private float progress;

    internal void Install(Harmony harmony, ManualLogSource logger)
    {
        log = logger;
        instance = this;
        var method = AccessTools.Method(typeof(Fsm), "EnterState", new[] { typeof(FsmState) });
        harmony.Patch(method, prefix: new HarmonyMethod(typeof(FishingMinigame), nameof(OnEnterState)));
        logger.LogInfo("Fishing minigame hook installed.");
    }

    private static void OnEnterState(Fsm __instance, ref FsmState __0)
    {
        if (__0?.Name != "Attack" || __instance.Name != "Control" || !__instance.Owner ||
            !__instance.Owner.name.StartsWith("Linecaster Lure", System.StringComparison.Ordinal) ||
            instance.fishing == __instance)
            return;

        // The lure also handles snagged quest items. Keep their original interaction.
        var snaggedItem = __instance.Variables.FindFsmBool("Send Snagged Item Events");
        if (snaggedItem?.Value == true)
        {
            instance.log.LogInfo("Keeping vanilla reeling for a snagged item.");
            return;
        }

        if (__instance.GetState("Attack Win") == null || __instance.GetState("Hook Fail") == null)
        {
            instance.log.LogWarning("Fishing minigame skipped: missing catch or escape state.");
            return;
        }

        var manager = GameManager.SilentInstance;
        if (!manager || !manager.inputHandler)
        {
            instance.log.LogWarning("Fishing minigame skipped: player input unavailable.");
            return;
        }

        var minigame = new FsmState(__instance) { Name = MinigameState };
        minigame.Actions = System.Array.Empty<FsmStateAction>();
        SetActiveState(__instance, minigame);
        __0 = minigame;
        instance.StartRound(__instance);
    }

    private void StartRound(Fsm fsm)
    {
        fishing = fsm;
        elapsed = 0f;
        bar = 0.5f;
        fish = 0.5f;
        progress = 0.35f;
        log.LogInfo("Fishing minigame started.");
    }

    private void Update()
    {
        if (fishing == null)
            return;

        if (!fishing.Owner || !fishing.Owner.isActiveAndEnabled || fishing.ActiveStateName != MinigameState)
        {
            fishing = null;
            return;
        }

        var manager = GameManager.SilentInstance;
        if (!manager || !manager.inputHandler || manager.IsGamePaused())
            return;

        var dt = Time.deltaTime;
        elapsed += dt;
        var actions = InputActions(manager.inputHandler);
        var held = actions.Cast.IsPressed || actions.QuickCast.IsPressed;
        bar = Mathf.Clamp(bar + (held ? 0.65f : -0.52f) * dt, HalfBar, 1f - HalfBar);
        fish = 0.5f + 0.23f * Mathf.Sin(elapsed * 1.65f) + 0.12f * Mathf.Sin(elapsed * 3.2f);
        var aligned = Mathf.Abs(fish - bar) <= HalfBar;
        progress = Mathf.Clamp01(progress + (aligned ? 0.27f : -0.16f) * dt);
        if (progress is > 0f and < 1f && elapsed < 20f)
            return;

        var won = progress >= 1f;
        var fsm = fishing;
        fishing = null;
        log.LogInfo(won ? "Fishing minigame won." : "Fishing minigame lost.");
        fsm.SetState(won ? "Attack Win" : "Hook Fail");
    }

    private void OnGUI()
    {
        if (fishing == null || !fishing.Owner || Event.current.type != EventType.Repaint ||
            !GameManager.SilentInstance || GameManager.SilentInstance.IsGamePaused())
            return;

        var uiWidth = Mathf.Min(180f, Screen.width * 0.24f);
        var trackHeight = Mathf.Min(290f, Screen.height * 0.52f);
        var x = Screen.width * 0.5f - uiWidth * 0.5f;
        var y = Screen.height * 0.5f - trackHeight * 0.5f;
        Fill(new Rect(x, y, uiWidth, trackHeight), new Color(0.05f, 0.08f, 0.10f, 0.94f));
        var track = new Rect(x + uiWidth * 0.33f, y + 18f, uiWidth * 0.34f, trackHeight - 36f);
        Fill(track, new Color(0.14f, 0.21f, 0.25f));
        Fill(new Rect(track.x, track.y + (1f - bar - HalfBar) * track.height, track.width,
            2f * HalfBar * track.height), new Color(0.29f, 0.68f, 0.65f));
        Fill(new Rect(track.x - 4f, track.y + (1f - fish) * track.height - 3f,
            track.width + 8f, 6f), new Color(1f, 0.92f, 0.71f));

        var meter = new Rect(track.xMax + 11f, track.y, 10f, track.height);
        Fill(meter, new Color(0.14f, 0.21f, 0.25f));
        Fill(new Rect(meter.x, meter.yMax - meter.height * progress, meter.width,
            meter.height * progress), new Color(0.96f, 0.71f, 0.40f));
    }

    private static void Fill(Rect rect, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
