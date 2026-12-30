using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The in-game layout, applied when a level loads: Sealy's health and energy, the speed dial and a smaller stick at the
/// bottom (that part of the screen was empty), the pause button, points and boss bar at the top. Also: the pause card's MUSIC / SOUND / VIBRATE
/// buttons are spread evenly around the card's middle (they sat off to the right), and the
/// "STARS LEFT" line stays under the top row, also on phones with a camera hole.
/// </summary>
public static class HudFixes
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => Apply(scene);
        Apply(SceneManager.GetActiveScene());
    }

    private static void Apply(Scene scene)
    {
        if (!scene.name.StartsWith("GameLevel")) return;
        var groups = Object.FindObjectsByType<AudioToggle>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(t => t.gameObject.scene == scene && t.transform.parent is RectTransform)
            .GroupBy(t => t.transform.parent);
        FitTallPhones();
        SealyBarsAtTheBottom();
        KeepGoalUnderTopRow();
        foreach (var g in groups) Centre(g.Select(t => (RectTransform)t.transform).ToList(), (RectTransform)g.Key);
    }

    // The level's own canvas was scaled by the screen's height: on a tall phone it was only 860 wide instead of 1080, so
    // the health and energy bars ran into each other. Now it fits the width there, like every other screen in the game.
    private static void FitTallPhones()
    {
        var hud = Object.FindFirstObjectByType<GameHud>(FindObjectsInactive.Include);
        var scaler = hud != null ? hud.GetComponentInParent<UnityEngine.UI.CanvasScaler>(true) : null;
        if (scaler != null && scaler.GetComponent<AutoMatch>() == null) scaler.gameObject.AddComponent<AutoMatch>();
    }

    public const float StickScale = 0.72f;

    private static void SealyBarsAtTheBottom()
    {
        var hud = Object.FindFirstObjectByType<GameHud>(FindObjectsInactive.Include);
        var safe = hud != null ? hud.GetComponentInChildren<SafeArea>(true) : null;
        if (safe == null) return;
        // One row along the bottom edge, below the sea floor: health on the left, energy on the right.
        BottomBar(safe.transform.Find("Health") as RectTransform, 0f, new Vector2(84f, 62f), new Vector2(500f, 60f));
        BottomBar(safe.transform.Find("Energy") as RectTransform, 1f, new Vector2(-34f, 62f), new Vector2(384f, 42f));

        var stick = hud.GetComponentInChildren<DragStick>(true);
        var holder = safe.transform.Find("Stick") as RectTransform;
        if (stick != null && holder != null)
        {
            holder.anchoredPosition = new Vector2(0f, 270f);
            holder.localScale = Vector3.one * StickScale;
            stick.drawnScale = StickScale;
        }
        SpeedDial.Create(safe.transform, new Vector2(112f, 200f));
    }

    private static void BottomBar(RectTransform bar, float side, Vector2 at, Vector2 size)
    {
        if (bar == null) return;
        bar.anchorMin = bar.anchorMax = new Vector2(side, 0f);
        bar.pivot = new Vector2(side, 0.5f);
        bar.anchoredPosition = at;
        bar.sizeDelta = size;
    }

    // The top row lives in the phone's safe area, the goal line did not.
    private static void KeepGoalUnderTopRow()
    {
        var ui = Object.FindFirstObjectByType<GameUIManagerScript>(FindObjectsInactive.Include);
        var hud = Object.FindFirstObjectByType<GameHud>(FindObjectsInactive.Include);
        var safe = hud != null ? hud.GetComponentInChildren<SafeArea>(true) : null;
        if (ui == null || safe == null) return;
        if (ui.playerboxleftui != null) UnderTopRow(ui.playerboxleftui, safe.transform);
        // Tuf's "FOOD LEFT" line (levels without a STARS LEFT line) gets the same place and the same look.
        var food = ui.tuffoodleftui;
        if (food == null) return;
        food.font = Juice.Font;
        food.fontSize = 44f;
        food.color = Color.white;
        if (Juice.TextMaterial != null) food.fontSharedMaterial = Juice.TextMaterial;   // the dark outline
        food.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        UnderTopRow(food, safe.transform);
    }

    private static void UnderTopRow(TMPro.TextMeshProUGUI text, Transform safe)
    {
        var line = text.rectTransform;
        if (line.IsChildOf(safe)) return;
        line.SetParent(safe, false);
        line.SetAsFirstSibling();   // behind the pause and win cards
        line.anchorMin = line.anchorMax = line.pivot = new Vector2(0.5f, 1f);
        line.anchoredPosition = new Vector2(0f, -150f);
        text.alignment = TMPro.TextAlignmentOptions.Top;
    }

    private static void Centre(List<RectTransform> row, RectTransform card)
    {
        if (row.Count < 2) return;
        // Only buttons on one line (same height) are a row.
        if (row.Max(r => r.position.y) - row.Min(r => r.position.y) > 5f) return;
        row.Sort((a, b) => a.position.x.CompareTo(b.position.x));
        float gap = (row[row.Count - 1].position.x - row[0].position.x) / (row.Count - 1);
        float middle = card.TransformPoint(card.rect.center).x;
        for (int i = 0; i < row.Count; i++)
        {
            var p = row[i].position;
            row[i].position = new Vector3(middle + (i - (row.Count - 1) * 0.5f) * gap, p.y, p.z);
        }
    }
}
