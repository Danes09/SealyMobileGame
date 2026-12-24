using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Small layout fixes applied when a level loads: the pause card's MUSIC / SOUND / VIBRATE
/// buttons are spread evenly around the card's middle (they sat off to the right).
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
        foreach (var g in groups) Centre(g.Select(t => (RectTransform)t.transform).ToList(), (RectTransform)g.Key);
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
