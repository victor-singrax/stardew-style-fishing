using BepInEx.Configuration;
using UnityEngine;

namespace StardewStyleFishing;

public sealed partial class FishingMinigame
{
    private FishingSettings preview;
    private (Color Window, Color Track) previewColors;

    internal static void PreviewArea(ConfigFile config, string key)
    {
        if (!instance) return;
        if (config == null)
        {
            instance.preview = null;
            return;
        }
        // Read the pending menu choices without applying them to a save.
        var options = instance.preview ??= new FishingSettings(config);
        instance.previewColors = (options.WindowTint, Color.clear);
        if (key != "Classic" && ColorUtility.TryParseHtmlString("#" +
            ((string)config["Area Colors", key].BoxedValue).Trim().TrimStart('#'), out var accent))
            instance.previewColors = options.AreaPalette(accent);
    }

    private void DrawPreview()
    {
        var previous = GUI.color;
        float scale = Mathf.Min(Screen.width / 850f, Screen.height / 1080f) * 0.78f;
        float top = Screen.height * 0.423f;
        try
        {
            for (int i = 0; i < 3; i++)
            {
                float left = Screen.width * 0.5f + ((i - 1) * 240 - 80) * scale;
                void Draw(Texture texture, float x, float y, float w, float h, Color tint)
                {
                    tint.a *= preview.Opacity;
                    GUI.color = tint;
                    GUI.DrawTexture(new Rect(left + x * scale, top + y * scale, w * scale, h * scale), texture);
                }
                Draw(frameTexture, 0, 0, 160, 520, preview.FrameTint);
                bool regional = previewColors.Track.a > 0;
                if (regional) Draw(Texture2D.whiteTexture, 41, 68, 58, 385, previewColors.Track);
                Draw(regional ? areaWindow : windowTexture, 37, 212, 66, 96, previewColors.Window);
                var icon = !preview.LureIcons || i == 0 ? reelbugTexture : i == 1 ? lavaIcon : lifebloodIcon;
                float size = preview.IconScale;
                Draw(icon, 70 - 28.5f * size, 260 - 19.5f * size, 57 * size, 39 * size, preview.MarkerTint);
                var meter = !preview.LureMeterEffects || i == 0 ? preview.MeterTint :
                    i == 1 ? preview.LavaMeter : preview.LifebloodMeter;
                if (i > 0 && preview.LureMeterEffects) Draw(halo, 102, 185, 34, 263, meter);
                Draw(Texture2D.whiteTexture, 114, 194, 10, 246, meter);
                var glow = preview.GlowTint;
                glow.a *= preview.Glow;
                Draw(glintTexture, 101, 178, 36, 32, glow);
            }
        }
        finally { GUI.color = previous; }
    }
}
