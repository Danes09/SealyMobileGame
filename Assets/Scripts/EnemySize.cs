using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Penguins are smaller than Sealy, so there is more room on a phone screen: the round ones that throw crates are half
/// Sealy's height, the ones with only a spear a little taller. They shrink toward their feet, so they still stand on
/// their platforms. Bosses keep their size: big means strong.
/// </summary>
public static class EnemySize
{
    public const float Round = 0.62f, Spear = 0.72f;
    private const float HitRoom = 1.25f;       // the hit box shrinks less than the picture, so they are not harder to hit

    // Before anything copies a penguin or remembers where it stands (Start, LevelCrowd, SurvivalMode).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) =>
        {
            if (!scene.name.StartsWith("GameLevel")) return;
            foreach (var e in Object.FindObjectsByType<EnemyManagerScript>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!e.IsBoss) Shrink(e);
        };
    }

    private static void Shrink(EnemyManagerScript e)
    {
        var t = e.transform;
        float k = t.Find("Crate") != null ? Round : Spear;
        float feet = Feet(t);
        t.localScale = new Vector3(t.localScale.x * k, t.localScale.y * k, t.localScale.z);
        t.position = new Vector3(t.position.x, feet + (t.position.y - feet) * k, t.position.z);

        var hit = e.GetComponent<CapsuleCollider2D>();
        if (hit != null)
        {
            hit.offset += new Vector2(0f, hit.size.y * (HitRoom - 1f) * 0.5f);   // grows up and sideways, not into the ledge
            hit.size *= HitRoom;
        }
    }

    /// <summary>The bottom of the penguin's feet. Worked out by hand: penguins on later floors are still switched off.</summary>
    public static float Feet(Transform penguin)
    {
        float lowest = float.MaxValue;
        foreach (var sr in penguin.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sprite == null || !sr.name.Contains("Leg")) continue;
            Bounds b = sr.sprite.bounds;
            for (int i = 0; i < 4; i++)
            {
                var corner = new Vector3(i % 2 == 0 ? b.min.x : b.max.x, i < 2 ? b.min.y : b.max.y, 0f);
                lowest = Mathf.Min(lowest, sr.transform.TransformPoint(corner).y);
            }
        }
        return lowest < float.MaxValue ? lowest : penguin.position.y - 0.4f * Mathf.Abs(penguin.lossyScale.y);
    }
}
