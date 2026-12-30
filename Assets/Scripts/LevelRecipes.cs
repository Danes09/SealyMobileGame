using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Levels 17-27 are put together by LevelPlans. Levels 28-50 are built on the 16 hand-made levels (copied scenes, see LevelInfo for which),
/// in three places with their own colours. Each one gets a little harder the further it is:
/// tougher enemies, faster enemies and bosses that throw more often. By level 50 enemies have
/// about 1.6x health and move 1.3x faster. Levels 1-16 are left exactly as they are.
/// </summary>
public static class LevelRecipes
{
    public const int FirstRemix = 17;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => Apply(scene);
        Apply(SceneManager.GetActiveScene());
    }

    /// <summary>0 at level 17, 1 at level 50.</summary>
    public static float Hardness(int level)
    {
        return Mathf.Clamp01((level - FirstRemix) / 33f);
    }

    private static void Apply(Scene scene)
    {
        int level = LevelProgress.LevelNumberOf(scene.name);
        if (level < FirstRemix || !scene.isLoaded) return;
        float t = Hardness(level);

        foreach (var e in Object.FindObjectsByType<EnemyManagerScript>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (e.gameObject.scene != scene) continue;
            float more = e.IsBoss ? 1f + 0.5f * t : 1f + 0.6f * t;
            e.enemyHealth = Mathf.Ceil(e.enemyHealth * more);
            e.enemyArmorHP = Mathf.Ceil(e.enemyArmorHP * more);
        }
        foreach (var m in Object.FindObjectsByType<EnemyMovementScript>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Scale(m, "movementSpeed", 1f + 0.3f * t);
        foreach (var b in Object.FindObjectsByType<PolarBearScript>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            b.shootRate *= 1f - 0.2f * t;
        foreach (var b in Object.FindObjectsByType<MiniBossScript>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            b.shootRate *= 1f - 0.2f * t;

        LevelPlans.Build(scene, level);
    }

    /// <summary>Multiplies a private float field (used for fields only set in the Inspector).</summary>
    public static void Scale(object target, string field, float by)
    {
        if (target == null) return;
        var f = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (f != null && f.FieldType == typeof(float)) f.SetValue(target, (float)f.GetValue(target) * by);
    }
}
