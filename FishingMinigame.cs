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
    private Texture2D frameTexture;
    private Texture2D windowTexture;
    private Texture2D reelbugTexture;
    private float elapsed;
    private float bar;
    private float fish;
    private float progress;

    internal void Install(Harmony harmony, ManualLogSource logger)
    {
        log = logger;
        frameTexture = LoadArt("Frame");
        windowTexture = LoadArt("Window");
        reelbugTexture = LoadArt("Reelbug");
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

        // Use a single coordinate system so both endpoints line up at any resolution.
        var scale = Mathf.Min(Screen.height / 1080f, Screen.width / 900f);
        var origin = new Vector2(Screen.width * 0.5f - 70f * scale,
            Screen.height * 0.5f - 260f * scale);
        var previous = GUI.color;
        var aligned = Mathf.Abs(fish - bar) <= HalfBar;
        var fade = Mathf.SmoothStep(0f, 1f, elapsed / 0.14f);

        void Draw(Texture texture, Rect bounds, Color tint)
        {
            tint.a *= fade;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(origin + bounds.position * scale, bounds.size * scale), texture);
        }

        try
        {
            Draw(frameTexture, new Rect(0, 0, 160, 520), Color.white);
            const float trackLength = 360f;
            const float bottom = 440f;
            var barHeight = trackLength * 2f * HalfBar;
            var barTop = bottom - (bar + HalfBar) * trackLength;
            var fishCenter = bottom - fish * trackLength;
            var fillHeight = progress * trackLength;
            var windowTint = aligned ? Color.white : new Color(0.78f, 0.77f, 0.91f, 0.8f);
            Draw(windowTexture, new Rect(37, barTop, 66, barHeight), windowTint);
            Draw(reelbugTexture, new Rect(39, fishCenter - 21, 62, 42), Color.white);
            var silk = new Color(1f, 0.95f, 0.82f);
            Draw(Texture2D.whiteTexture, new Rect(114, bottom - fillHeight, 10, fillHeight), silk);
        }
        finally
        {
            GUI.color = previous;
        }
    }

    private static Texture2D LoadArt(string name)
    {
        var assembly = typeof(FishingMinigame).Assembly;
        using var stream = assembly.GetManifestResourceStream($"Art.{name}.png");
        using var buffer = new System.IO.MemoryStream();
        stream.CopyTo(buffer);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            hideFlags = HideFlags.HideAndDontSave
        };
        if (!ImageConversion.LoadImage(texture, buffer.ToArray(), true))
        {
            Destroy(texture);
            throw new System.IO.InvalidDataException($"Could not load fishing artwork: {name}");
        }
        return texture;
    }

    private void OnDestroy()
    {
        Destroy(frameTexture);
        Destroy(windowTexture);
        Destroy(reelbugTexture);
    }
}
