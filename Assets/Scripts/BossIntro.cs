using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Movie-style boss entrance, once per level when the boss floor arrives: the game pauses, black bars
/// slide in at the top and bottom, the camera zooms in close on the boss while it roars and its name
/// shows, then the camera pulls back out to the arena view (15% wider than normal) and play goes on.
/// Lives on the camera, so it resets with every level.
/// </summary>
public class BossIntro : MonoBehaviour
{
    public const float ArenaZoom = 1.15f;
    private const float In = 0.55f, Hold = 1.4f, Out = 0.75f;

    private Vector3 homePos;
    private float baseSize;

    /// <summary>Where the camera rests on the boss floor (before any close-up).</summary>
    public static Vector3 Home(Camera cam)
    {
        var intro = cam.GetComponent<BossIntro>();
        return intro != null ? intro.homePos : cam.transform.position;
    }

    /// <summary>Camera size for the boss fight: a little wider than the normal view.</summary>
    public static float ArenaSize(Camera cam)
    {
        var intro = cam.GetComponent<BossIntro>();
        return CameraFit.ArenaSize(intro != null ? intro.baseSize : cam.orthographicSize);
    }

    public static void Play(Camera cam, EnemyManagerScript boss, SpriteRenderer sprite)
    {
        if (cam == null || cam.GetComponent<BossIntro>() != null) return;
        var intro = cam.gameObject.AddComponent<BossIntro>();
        intro.homePos = cam.transform.position;
        intro.baseSize = cam.orthographicSize;
        intro.StartCoroutine(intro.Run(cam, boss, sprite));
    }

    private static float Smooth(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

    private IEnumerator Run(Camera cam, EnemyManagerScript boss, SpriteRenderer sprite)
    {
        Time.timeScale = 0f;
        // A hit flash that was playing would freeze in front of the boss for the whole intro.
        foreach (var fx in FindObjectsByType<ParticleSystemRenderer>(FindObjectsSortMode.None))
            if (fx.sortingOrder >= 400) fx.forceRenderingOff = true;

        // Black bars and the name card.
        var canvas = SealyUI.Screen("BossIntro", 95);
        const float barHeight = 250f;
        var top = Bar(canvas.transform, "TopBar", true);
        var bottom = Bar(canvas.transform, "BottomBar", false);
        var title = SealyUI.Label(bottom, BossBar.NameOf(boss), new Vector2(0f, 20f), 96f, new Color(1f, 0.86f, 0.3f), 1000f);
        var subtitle = SealyUI.Label(top, "BOSS FIGHT!", new Vector2(0f, -20f), 60f, new Color(1f, 0.45f, 0.4f), 1000f);
        title.alpha = subtitle.alpha = 0f;

        Bounds b = sprite.bounds;
        Vector3 focus = new Vector3(b.center.x, b.center.y - b.size.y * 0.05f, homePos.z);
        float closeSize = Mathf.Clamp(b.size.y * 1.1f, 1.8f, 3.2f);
        float arenaSize = CameraFit.ArenaSize(baseSize);

        // 1. Bars in, zoom in on the boss.
        float t0 = Time.unscaledTime;
        while (Time.unscaledTime < t0 + In)
        {
            float k = Smooth((Time.unscaledTime - t0) / In);
            cam.transform.position = Vector3.Lerp(homePos, focus, k);
            cam.orthographicSize = Mathf.Lerp(baseSize, closeSize, k);
            top.sizeDelta = bottom.sizeDelta = new Vector2(0f, barHeight * k);
            yield return null;
        }

        // 2. Roar, with its name.
        var life = boss.GetComponent<BossLife>();
        if (life != null) life.Roar(1.1f);
        GameAudio.Play("stun", 1f, 0f);
        SealyHaptics.Buzz(0.4f, 0.8f);
        t0 = Time.unscaledTime;
        while (Time.unscaledTime < t0 + Hold)
        {
            float k = (Time.unscaledTime - t0) / Hold;
            float pop = Smooth(k / 0.2f);
            title.alpha = subtitle.alpha = pop;
            title.transform.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, pop);
            // A small push in while it roars.
            cam.orthographicSize = closeSize * (1f - 0.06f * Mathf.Sin(Mathf.Clamp01(k / 0.8f) * Mathf.PI));
            yield return null;
        }

        // 3. Pull back out to the arena, bars away.
        t0 = Time.unscaledTime;
        while (Time.unscaledTime < t0 + Out)
        {
            float k = Smooth((Time.unscaledTime - t0) / Out);
            cam.transform.position = Vector3.Lerp(focus, homePos, k);
            cam.orthographicSize = Mathf.Lerp(closeSize, arenaSize, k);
            top.sizeDelta = bottom.sizeDelta = new Vector2(0f, barHeight * (1f - k));
            title.alpha = subtitle.alpha = 1f - k;
            yield return null;
        }
        cam.transform.position = homePos;
        cam.orthographicSize = arenaSize;
        Destroy(canvas.gameObject);
        Time.timeScale = 1f;
    }

    private static RectTransform Bar(Transform parent, string name, bool atTop)
    {
        var img = SealyUI.Box(parent, name, Vector2.zero, Vector2.zero, Color.black);
        img.raycastTarget = true;     // nothing can be tapped during the intro
        var rt = img.rectTransform;
        rt.anchorMin = new Vector2(0f, atTop ? 1f : 0f);
        rt.anchorMax = new Vector2(1f, atTop ? 1f : 0f);
        rt.pivot = new Vector2(0.5f, atTop ? 1f : 0f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, 0f);
        return rt;
    }
}
