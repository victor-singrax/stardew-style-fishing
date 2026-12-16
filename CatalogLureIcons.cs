using HarmonyLib;
using TMProOld;
using UnityEngine;

namespace StardewStyleFishing;

// Follow the text mesh so wrapped descriptions and translated names move the icons too.
internal sealed class CatalogLureIcons
{
    private readonly TextMeshPro text;
    private readonly SpriteRenderer[] icons = new SpriteRenderer[3];
    private readonly string[] labels = new string[3];
    private string previous;

    internal CatalogLureIcons(CollectionViewBoard board, ToolItemCycleState caster)
    {
        text = Traverse.Create(board).Field("descriptionText").GetValue<TextMeshPro>();
        var states = Traverse.Create(caster).Field("states").GetValue<System.Array>();
        if (!text || states == null) return;
        var mesh = text.GetComponent<MeshRenderer>();
        if (!mesh) return;
        for (int i = 0; i < icons.Length && i < states.Length; i++)
        {
            var state = states.GetValue(i);
            if (state == null) continue;
            var sprite = Traverse.Create(state).Field("InventorySprite").GetValue<Sprite>();
            if (!sprite) continue;
            labels[i] = "      " + FishingSpots.LureName(i);
            var go = new GameObject("Catalog lure " + i) { layer = text.gameObject.layer };
            go.transform.SetParent(text.transform, false);
            var icon = icons[i] = go.AddComponent<SpriteRenderer>();
            icon.sprite = sprite;
            icon.sortingLayerID = mesh.sortingLayerID;
            icon.sortingOrder = mesh.sortingOrder + 1;
            icon.enabled = false;
        }
    }

    internal void Refresh()
    {
        if (!text || !text.isActiveAndEnabled || previous == text.text) return;
        previous = text.text;
        foreach (var icon in icons) if (icon) icon.enabled = false;
        if (string.IsNullOrEmpty(previous) || !previous.Contains("      ")) return;
        text.ForceMeshUpdate();
        var info = text.textInfo;
        for (int i = 0; i < icons.Length; i++)
        {
            var icon = icons[i];
            if (!icon) continue;
            var label = labels[i];
            for (int j = 0; j + label.Length <= info.characterCount; j++)
            {
                int matched = 0;
                while (matched < label.Length && info.characterInfo[j + matched].character == label[matched])
                    matched++;
                if (matched != label.Length) continue;
                var c = info.characterInfo[j + 6];
                float h = c.ascender - c.descender;
                var bounds = icon.sprite.bounds;
                float scale = h * 0.95f / Mathf.Max(bounds.size.x, bounds.size.y);
                icon.transform.localScale = Vector3.one * scale;
                icon.transform.localPosition = new Vector3((info.characterInfo[j].origin + c.origin) * 0.5f,
                    (c.ascender + c.descender) * 0.5f, -0.01f) - bounds.center * scale;
                icon.enabled = true;
                break;
            }
        }
    }
}
