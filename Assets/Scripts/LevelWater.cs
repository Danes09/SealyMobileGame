using System.Collections.Generic;
using Cainos.InteractablePixelWater;
using Cainos.InteractivePixelWater;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Living water for every level. The old water picture (the RavingBots
/// "Water 2D Material" mesh, or the flat blue sprites) is hidden and a Cainos "Interactive Pixel Water"
/// surface takes their place: it ripples where the ball lands and where Sealy dives and jumps, and bends
/// what is under it. Looks only: its collider and floating force stay off, so the ball and Sealy move
/// exactly as before. It follows the old water, so filling and floor changes still work.
/// Drawn with our own cartoon shader (Resources/SealyWater) instead of the pack's pixel-art one.
/// </summary>
public class LevelWater : MonoBehaviour
{
    private const int Order = 45;                 // over Sealy, the ball and items, under effects and enemies' bars
    private const float MaxDepth = 9f;

    private class Pool
    {
        public Renderer body;
        public PixelWater water;
        public MeshRenderer look;
    }

    private class Mover
    {
        public Rigidbody2D rb;
        public float radius;
        public Vector2 last;
        public bool touching;
    }

    private static Material material;
    private readonly List<Renderer> bodies = new List<Renderer>();
    private readonly List<Pool> pools = new List<Pool>();
    private readonly Dictionary<Rigidbody2D, Mover> movers = new Dictionary<Rigidbody2D, Mover>();
    private float nextLook;

    /// <summary>How many ripples were made in this level. Used by tests.</summary>
    public static int Ripples { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => Begin(scene);
        Begin(SceneManager.GetActiveScene());
    }

    private static void Begin(Scene scene)
    {
        PixelWaterRendererFeature.Skip = true;
        Ripples = 0;
        if (!scene.name.StartsWith("GameLevel") || FindFirstObjectByType<LevelWater>() != null) return;
        var shader = Resources.Load<Shader>("SealyWater");
        if (shader == null || !shader.isSupported) return;      // keep the old flat water
        if (material == null) material = new Material(shader);
        var look = LevelLook.For(LevelLook.LevelOf(scene));
        material.SetColor("_Water", look.water);
        material.SetColor("_Top", look.waterTop);
        new GameObject("LevelWater").AddComponent<LevelWater>();
    }

    private void Start()
    {
        foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            bool body = sr.name.StartsWith("WaterBody");
            if (!body && sr.name != "WaterSurface") continue;
            // Helper sprites that were never visible stay out of it.
            if (body && sr.enabled && sr.color.a >= 0.05f && sr.sprite != null) bodies.Add(sr);
            sr.forceRenderingOff = true;
        }
        foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!mr.name.StartsWith("Water 2D")) continue;
            if (mr.enabled) bodies.Add(mr);
            mr.forceRenderingOff = true;
        }
    }

    private void LateUpdate()
    {
        bool any = false;
        foreach (var body in bodies)
        {
            if (body == null) continue;
            var pool = pools.Find(p => p.body == body);
            bool wanted = Shown(body) && !Covered(body);
            if (!wanted) { if (pool != null) pool.water.gameObject.SetActive(false); continue; }
            if (pool == null) pools.Add(pool = Make(body));
            pool.water.gameObject.SetActive(true);
            Follow(pool);
            any = true;
        }
        PixelWaterRendererFeature.Skip = !any;
    }

    private static bool Shown(Renderer sr) { return sr.enabled && sr.gameObject.activeInHierarchy; }

    // Some levels have two water sprites on top of each other: one is enough.
    private bool Covered(Renderer body)
    {
        foreach (var other in bodies)
        {
            if (other == body) return false;
            if (other != null && Shown(other) && Mathf.Abs(other.bounds.max.y - body.bounds.max.y) < 1f
                && Mathf.Abs(other.bounds.center.x - body.bounds.center.x) < 1f) return true;
        }
        return false;
    }

    private Pool Make(Renderer body)
    {
        var go = new GameObject("Water (living)");
        go.layer = 4;                                       // Water: left out of the picture behind the water
        go.transform.SetParent(transform, false);
        // Made before the water script so it finds them switched off and never touches the physics.
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.enabled = false;
        var force = go.AddComponent<BuoyancyEffector2D>();
        force.colliderMask = 0;
        force.enabled = false;

        var water = go.AddComponent<PixelWater>();
        Rect r = Area(body);
        water.size = new Vector2(r.width, r.height);
        water.dragEnabled = water.splashEnabled = water.bubbleEnabled = false;   // Juice already does splashes
        water.waveLimit = 0.26f;
        water.waveTension = 1.5f;
        water.waveDamping = 0.6f;
        water.Refresh();

        var look = go.GetComponent<MeshRenderer>();
        look.sortingLayerID = body.sortingLayerID;
        look.sortingOrder = Order;
        look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        look.receiveShadows = false;
        return new Pool { body = body, water = water, look = look };
    }

    // Where the water is: the old picture's place, but between the walls and with its top on the very
    // surface the ball bounces on (the old picture was a bit off).
    private static Rect Area(Renderer body)
    {
        Bounds b = body.bounds;
        float left = b.min.x, right = b.max.x, top = b.max.y;
        Rect inside;
        if (PlayArea.TryGet(out inside)) { left = Mathf.Max(left, inside.xMin); right = Mathf.Min(right, inside.xMax); }
        float surface;
        if (PlayArea.TryWaterTop(out surface) && Mathf.Abs(surface - top) < 1.5f) top = surface;
        return new Rect(left, top - Mathf.Min(MaxDepth, b.size.y), Mathf.Max(0.5f, right - left), Mathf.Min(MaxDepth, b.size.y));
    }

    private static void Follow(Pool pool)
    {
        Rect r = Area(pool.body);
        var size = new Vector2(r.width, r.height);
        if (Mathf.Abs(size.x - pool.water.size.x) > 0.05f || Mathf.Abs(size.y - pool.water.size.y) > 0.5f) pool.water.Size = size;
        pool.water.transform.position = new Vector3(r.center.x, r.yMax - pool.water.size.y, 0f);
        if (pool.look.sharedMaterial != material) pool.look.sharedMaterial = material;
    }

    // ------------------------------------------------------------------ ripples

    private void FixedUpdate()
    {
        if (Time.unscaledTime > nextLook) { nextLook = Time.unscaledTime + 0.3f; FindMovers(); }
        foreach (var m in movers.Values)
        {
            if (m.rb == null || !m.rb.gameObject.activeInHierarchy) continue;
            Vector2 at = m.rb.position, v = m.rb.linearVelocity;
            bool touching = false;
            foreach (var p in pools)
            {
                if (!p.water.gameObject.activeSelf) continue;
                float top = p.water.TopPos;
                if (at.x < p.water.LeftPos || at.x > p.water.RightPos || Mathf.Abs(at.y - top) > m.radius + 0.12f) continue;
                touching = true;
                if (!m.touching)
                {
                    // First touch: push down where it lands, pull up where it leaves. The speed just before counts,
                    // because the ball has already bounced by now.
                    float hit = Mathf.Abs(m.last.y) > Mathf.Abs(v.y) ? m.last.y : v.y;
                    if (Mathf.Abs(hit) < 0.6f) continue;
                    p.water.AddWave(at, m.radius, Mathf.Clamp(hit * 0.11f, -0.95f, 0.95f));
                    Ripples++;
                }
                else if (Mathf.Abs(v.x) > 0.8f)
                {
                    // Swimming along the surface: a small bow wave in front.
                    p.water.AddWave(at + new Vector2(Mathf.Sign(v.x) * m.radius, 0f), 0.2f, Mathf.Min(0.05f, Mathf.Abs(v.x) * 0.01f));
                }
            }
            m.touching = touching;
            m.last = v;
        }
    }

    private void FindMovers()
    {
        foreach (var b in FindObjectsByType<BouncingBall>(FindObjectsSortMode.None)) Track(b.GetComponent<Rigidbody2D>());
        foreach (var c in FindObjectsByType<FallingCrate>(FindObjectsSortMode.None)) Track(c.GetComponent<Rigidbody2D>());
        foreach (var s in FindObjectsByType<SeaMine>(FindObjectsSortMode.None)) Track(s.GetComponent<Rigidbody2D>());
        var me = PlayerManagerScript.Instance;
        if (me != null) Track(me.GetComponentInParent<Rigidbody2D>() ?? me.GetComponentInChildren<Rigidbody2D>());
        var gone = new List<Rigidbody2D>();
        foreach (var k in movers.Keys) if (k == null) gone.Add(k);
        foreach (var k in gone) movers.Remove(k);
    }

    private void Track(Rigidbody2D rb)
    {
        if (rb == null || movers.ContainsKey(rb)) return;
        var c = rb.GetComponentInChildren<Collider2D>();
        movers[rb] = new Mover { rb = rb, radius = c != null ? Mathf.Clamp(c.bounds.extents.x, 0.15f, 0.55f) : 0.3f };
    }

    private void OnDestroy() { PixelWaterRendererFeature.Skip = true; }
}
