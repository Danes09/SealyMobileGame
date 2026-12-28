using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level layouts on top of the hand-made scenes:
///  * "first penguin" levels put that penguin in the middle of the screen on an ice floe;
///  * squad levels add extra penguins on floating ice floes, so up to 10 are on screen at once.
/// Extra penguins vanish together with the floor they belong to when the camera moves up.
/// </summary>
public class LevelCrowd : MonoBehaviour
{
    // Level -> how many penguins should be on the first screen.
    private static readonly Dictionary<int, int> Crowd = new Dictionary<int, int>
    {
        { 23, 5 }, { 30, 6 }, { 31, 5 }, { 38, 7 }, { 39, 6 }, { 42, 6 }, { 45, 10 }, { 46, 8 },
    };
    private static readonly HashSet<int> MiddleFirst = new HashSet<int> { 8, 20, 35 };

    private int level;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => Begin(scene);
        Begin(SceneManager.GetActiveScene());
    }

    private static void Begin(Scene scene)
    {
        int level = LevelProgress.LevelNumberOf(scene.name);
        if (!Crowd.ContainsKey(level) && !MiddleFirst.Contains(level)) return;
        new GameObject("LevelCrowd").AddComponent<LevelCrowd>().level = level;
    }

    private IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(0.2f);
        var cam = Camera.main;
        if (cam == null) yield break;
        var onScreen = new List<EnemyManagerScript>();
        foreach (var e in FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None))
        {
            if (e.IsBoss || e.enemyHealth <= 0f) continue;
            var vp = cam.WorldToViewportPoint(e.transform.position);
            if (vp.x > -0.05f && vp.x < 1.05f && vp.y > 0f && vp.y < 1f) onScreen.Add(e);
        }
        if (onScreen.Count == 0) yield break;

        if (MiddleFirst.Contains(level))
        {
            var first = onScreen[0];
            var root = Root(first);
            var p = root.transform.position;
            root.transform.position = new Vector3(cam.transform.position.x, p.y, p.z);
            foreach (var m in root.GetComponentsInChildren<EnemyMovementScript>()) m.enabled = false;
            Floe(first.transform, root);
        }

        int want;
        if (!Crowd.TryGetValue(level, out want) || want <= onScreen.Count) yield break;

        // Free spots in the middle of the screen, between the wall ledges, above the water.
        float water;
        if (!PlayArea.TryWaterTop(out water)) water = cam.transform.position.y - cam.orthographicSize * 0.3f;
        float top = cam.transform.position.y + cam.orthographicSize - 1.6f;
        var spots = new List<Vector3>();
        for (float y = water + 1.2f; y < top; y += 1.3f)
            foreach (float x in new[] { -1.6f, -0.55f, 0.55f, 1.6f })
                spots.Add(new Vector3(cam.transform.position.x + x + (Mathf.Repeat(y, 2.9f) > 1.45f ? 0.3f : -0.3f), y, 0f));
        spots.RemoveAll(s => onScreen.Exists(e => Vector2.Distance(e.transform.position, s) < 1.1f));

        int add = Mathf.Min(want - onScreen.Count, spots.Count);
        Debug.Log("[LevelCrowd] level " + level + ": on screen " + onScreen.Count + ", free spots " + spots.Count + ", adding " + add);
        for (int i = 0; i < add; i++)
        {
            var source = onScreen[i % onScreen.Count];
            var root = Root(source);
            var spot = spots[(i * 2 + 1) % spots.Count];
            spots.Remove(spot);
            var copy = Instantiate(root, root.transform.parent);
            copy.name = root.name + " (crowd)";
            Vector3 shift = spot - source.transform.position;
            copy.transform.position = root.transform.position + new Vector3(shift.x, shift.y, 0f);
            foreach (var m in copy.GetComponentsInChildren<EnemyMovementScript>()) m.enabled = false;
            var enemy = copy.GetComponentInChildren<EnemyManagerScript>();
            Floe(enemy != null ? enemy.transform : copy.transform, copy);
            copy.AddComponent<FollowFloor>().source = root;
            Juice.Ring(spot, 0.9f, 0.3f, new Color(0.8f, 0.95f, 1f));
        }
    }

    private static GameObject Root(EnemyManagerScript e)
    {
        var mover = e.GetComponentInParent<EnemyMovementScript>();
        return mover != null ? mover.gameObject : e.gameObject;
    }

    // A small floating ice floe under a penguin's feet.
    private static void Floe(Transform enemy, GameObject owner)
    {
        float feet = enemy.position.y - 0.45f * Mathf.Abs(enemy.lossyScale.y);
        foreach (var sr in enemy.GetComponentsInChildren<SpriteRenderer>())
            if (sr.sprite != null) feet = Mathf.Min(feet, sr.bounds.min.y);
        var go = new GameObject("IceFloe");
        go.transform.SetParent(owner.transform, true);
        go.transform.position = new Vector3(enemy.position.x, feet - 0.02f, enemy.position.z);
        var sr2 = go.AddComponent<SpriteRenderer>();
        sr2.sprite = SealyShapes.Circle;
        sr2.color = new Color(0.86f, 0.95f, 1f);
        sr2.sortingOrder = 1;
        float ppuSize = SealyShapes.Circle.bounds.size.x;
        go.transform.localScale = Vector3.Scale(new Vector3(0.85f / ppuSize, 0.19f / ppuSize, 1f), new Vector3(1f / owner.transform.lossyScale.x, 1f / owner.transform.lossyScale.y, 1f));
        var edge = new GameObject("Edge").AddComponent<SpriteRenderer>();
        edge.transform.SetParent(go.transform, false);
        edge.transform.localPosition = new Vector3(0f, -0.12f * ppuSize, 0f);
        edge.sprite = SealyShapes.Circle;
        edge.color = new Color(0.55f, 0.75f, 0.92f);
        edge.sortingOrder = 0;
    }

    /// <summary>An extra penguin leaves once the camera has moved up past its floor.</summary>
    private class FollowFloor : MonoBehaviour
    {
        public GameObject source;
        private void Update()
        {
            var cam = Camera.main;
            if (cam != null && transform.position.y < cam.transform.position.y - cam.orthographicSize - 1f) gameObject.SetActive(false);
        }
    }
}
