using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Makes bosses feel alive: they breathe, sway and hop while idle, wind up (lean back, shake,
/// glow red) before every throw, lunge when they throw, flinch when hit, and get ANGRY below
/// half health (redder, faster). The polar bear boss is the team's own armoured bear from the concept
/// sheet: it stands calmly and throws its arms up to roar and to throw (the Polar King has the horned helmet). Some late levels bring in extra bosses next to the first one.
/// </summary>
public class BossLife : MonoBehaviour
{
    // Extra bosses per level: B = polar bear, C = spear captain.
    private static readonly Dictionary<int, string> Crew = new Dictionary<int, string>
    {
        { 47, "C" }, { 48, "C" }, { 49, "B" }, { 50, "CC" },
    };

    private EnemyManagerScript boss;
    private Transform body;
    private SpriteRenderer sprite;
    private Vector3 baseScale, basePos;
    private Color baseColour = Color.white;
    private float windUntil = -1f, windLength = 1f, lungeUntil = -1f, hitUntil = -1f, seed;
    private bool angry;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => AttachAll(scene);
        AttachAll(SceneManager.GetActiveScene());
    }

    private static void AttachAll(Scene scene)
    {
        if (!scene.isLoaded) return;
        foreach (var e in Object.FindObjectsByType<EnemyManagerScript>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (e.IsBoss && e.GetComponent<BossLife>() == null) e.gameObject.AddComponent<BossLife>().Setup();
        int level = LevelProgress.LevelNumberOf(scene.name);
        string crew;
        if (Crew.TryGetValue(level, out crew)) new GameObject("BossCrew").AddComponent<BossCrew>().crew = crew;
    }

    public void Setup()
    {
        boss = GetComponent<EnemyManagerScript>();
        sprite = null;
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true)) if (sprite == null || sr.name == "EnemySprite") sprite = sr;
        if (sprite == null) { enabled = false; return; }
        body = sprite.transform == transform ? transform : sprite.transform;
        if (boss.isPolarBear) MakeBear();
        baseScale = body.localScale;
        basePos = body.localPosition;
        baseColour = sprite.color;
        seed = Random.Range(0f, 10f);
    }

    // The polar bear picture replaces the placeholder penguin, a bit bigger (the King biggest).
    private void MakeBear()
    {
        int level = LevelProgress.CurrentLevelNumber();
        bool king = level == 16 || level == 50 || level == 0;
        var pic = Load(king ? "Bosses/polar_king" : "Bosses/polar_bear");
        if (pic == null) return;
        float oldHeight = sprite.sprite != null ? sprite.sprite.bounds.size.y * body.localScale.y : 1f;
        float oldFeet = sprite.sprite != null ? sprite.bounds.min.y : transform.position.y;
        float grow = king ? 1.35f : 1.2f;
        sprite.sprite = pic;              // pivot at the feet
        idlePose = pic;
        roarPose = king ? null : Load("Bosses/polar_bear_roar");
        sprite.color = Color.white;
        float s = oldHeight * grow / pic.bounds.size.y;
        body.localScale = new Vector3(body.localScale.x < 0f ? -s : s, s, 1f);
        body.position = new Vector3(body.position.x, oldFeet, body.position.z);
        // Hit box follows the new, taller body.
        Bounds b = sprite.bounds;
        Vector2 local = transform.InverseTransformPoint(b.center);
        Vector2 size = new Vector2(b.size.x * 0.55f / Mathf.Abs(transform.lossyScale.x), b.size.y * 0.9f / Mathf.Abs(transform.lossyScale.y));
        var capsule = GetComponent<CapsuleCollider2D>();
        if (capsule != null) { capsule.offset = local; capsule.size = size; capsule.direction = CapsuleDirection2D.Vertical; }
        var box = GetComponent<BoxCollider2D>();
        if (box != null) { box.offset = local; box.size = size; }
    }

    private Sprite idlePose, roarPose;

    // Arms up and mouth open while roaring, winding up, throwing or being hit.
    private void Pose()
    {
        if (idlePose == null || roarPose == null) return;
        bool roar = Time.unscaledTime < roarUntil || Time.time < windUntil || Time.time < lungeUntil + 0.25f || Time.time < hitUntil;
        var want = roar ? roarPose : idlePose;
        if (sprite.sprite != want) sprite.sprite = want;
    }

    private static Sprite Load(string path)
    {
        var s = Resources.Load<Sprite>(path);
        if (s != null) return s;
        var tex = Resources.Load<Texture2D>(path);
        return tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f) : null;
    }

    // ------------------------------------------------------------------ hooks

    public static void WindUp(Transform t, float seconds)
    {
        var life = t != null ? t.GetComponentInParent<BossLife>() : null;
        if (life == null) return;
        life.windLength = Mathf.Max(0.1f, seconds);
        life.windUntil = Time.time + life.windLength;
    }

    public static void Lunge(Transform t)
    {
        var life = t != null ? t.GetComponentInParent<BossLife>() : null;
        if (life != null) life.lungeUntil = Time.time + 0.3f;
    }

    public static void Hit(Transform t)
    {
        var life = t != null ? t.GetComponentInParent<BossLife>() : null;
        if (life != null) life.hitUntil = Time.time + 0.22f;
    }

    // ------------------------------------------------------------------ standing on a platform

    private bool standPending = true;
    private float stillFor;
    private Vector3 lastCam;
    private float enabledAt;
    private void OnEnable() { standPending = true; stillFor = 0f; enabledAt = Time.unscaledTime; }

    // Waits for the camera to settle on the boss's floor, then sets up the arena: the whole boss on
    // screen just below the HUD (far from Sealy), the lower penguins gone, and the bear's walking ledge.
    private void FitWhenCameraSettles()
    {
        var cam = Camera.main;
        if (cam == null) { StandOnPlatform(); return; }
        // Let the camera finish its move to this floor (real time, so slow-motion and shakes don't matter).
        var mover = CameraControlScript.instance;
        float wait = (mover != null ? mover.transitionDuration : 1f) + 0.3f;
        if (Time.unscaledTime < enabledAt + wait) return;
        // Work in the arena view: where the camera rests on this floor, zoomed out 15%.
        Vector3 home = BossIntro.Home(cam);
        float size = BossIntro.ArenaSize(cam);
        float half = size * cam.aspect;
        Rect view = new Rect(home.x - half, home.y - size, half * 2f, size * 2f);
        float headLine = home.y + size * 0.8f;                     // 90% up the screen, just below the HUD bars
        float floorTop = home.y + size * 1.7f;
        Bounds b = sprite.bounds;
        if (b.min.y > floorTop || b.max.y < view.yMin) return;     // not the boss floor yet: look again next frame
        Debug.Log("[BossLife] arena for " + name + " (arena camera size " + size.ToString("0.00") + ")");

        // Head under the HUD: first get a little smaller, then (if still too tall) come down just
        // below the HUD. The boss stays high up, far from Sealy.
        if (b.max.y > headLine)
        {
            float f = Mathf.Clamp((headLine - b.min.y) / Mathf.Max(0.01f, b.size.y), 0.8f, 1f);
            if (f < 1f)
            {
                float feet = b.min.y;
                body.localScale = baseScale = Vector3.Scale(baseScale, new Vector3(f, f, 1f));
                body.position += new Vector3(0f, feet - sprite.bounds.min.y, 0f);
                basePos = body.localPosition;
                var capsule = GetComponent<CapsuleCollider2D>();
                if (capsule != null) { capsule.size *= f; capsule.offset = transform.InverseTransformPoint(sprite.bounds.center); }
                var box = GetComponent<BoxCollider2D>();
                if (box != null) { box.size *= f; box.offset = transform.InverseTransformPoint(sprite.bounds.center); }
            }
            float over = sprite.bounds.max.y - headLine;
            if (over > 0f) transform.position -= new Vector3(0f, over, 0f);
            Physics2D.SyncTransforms();
        }
        // The penguins under the boss stay (they used to vanish here, which looked like a bug).
        if (boss.isPolarBear) SetUpWalk();      // lays the long walking ledge under its feet
        Physics2D.SyncTransforms();
        StandOnPlatform();
        BossIntro.Play(cam, boss, sprite);       // once per level: movie bars, close-up, then the arena zoom
    }

    /// <summary>The roar during the boss intro (runs on real time, the game is paused then).</summary>
    public void Roar(float seconds) { roarUntil = Time.unscaledTime + seconds; roarLength = seconds; }
    private float roarUntil = -1f, roarLength = 1f;

    // ------------------------------------------------------------------ boss arena

    /// <summary>The boss floor keeps the boss and the penguins up beside it; the lower penguins leave
    /// so there is open space between the boss and Sealy. Their points move to the boss, so the level
    /// can still be won.</summary>
    private void MakeArena(Rect view)
    {
        float feet = sprite.bounds.min.y;
        foreach (var e in FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None))
        {
            if (e.IsBoss || e.enemyHealth <= 0f) continue;
            Vector2 ep = e.transform.position;
            if (ep.x < view.xMin - 0.5f || ep.x > view.xMax + 0.5f || ep.y < view.yMin || ep.y > view.yMax) continue;
            if (e.transform.position.y > feet - 0.8f) continue;     // up beside the boss: stays
            boss.enemyValue += e.enemyValue;
            Juice.Ring(e.transform.position, 0.8f, 0.3f, new Color(0.85f, 0.95f, 1f));
            var root = e.mainObject != null ? e.mainObject : e.gameObject;
            root.SetActive(false);
        }
    }

    // ------------------------------------------------------------------ walking bear

    private bool walking;
    private float walkMin, walkMax, walkDir = 1f, pauseUntil;

    /// <summary>The bear walks slowly left and right along its ledge (a long snowy ledge is laid
    /// down in the ice levels), stopping while it winds up and throws.</summary>
    private void SetUpWalk()
    {
        if (walking) return;
        float feet = sprite.bounds.min.y, x = transform.position.x;
        float half = 1.25f;
        Rect area;
        if (PlayArea.TryGet(out area)) half = Mathf.Min(half, area.width * 0.5f - sprite.bounds.extents.x - 0.2f);
        // Another boss close by (levels with several bosses): only a short walk, so they don't bump.
        foreach (var other in FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None))
            if (other != boss && other.IsBoss && Mathf.Abs(other.transform.position.x - x) < 3f) half = Mathf.Min(half, 0.35f);
        if (half < 0.3f) return;
        if (LevelArt.IsIceLevel(SceneManager.GetActiveScene().name) && LevelArt.Get != null && LevelArt.Get.snowLedge != null)
        {
            float width = half * 2f + sprite.bounds.size.x * 0.9f;
            var ledge = new GameObject("Platform (bear walk)");
            ledge.layer = 8;
            LevelArt.Ledge(ledge.transform, new Bounds(new Vector3(x, feet - 0.2f, 0f), new Vector3(width, 0.4f, 0f)), sprite.sortingLayerID, sprite.sortingOrder - 1);
            var col = ledge.AddComponent<BoxCollider2D>();
            col.offset = new Vector2(x, feet - 0.2f);
            col.size = new Vector2(width, 0.4f);
            col.isTrigger = true;               // looks only: the ball passes through, never rests on it
        }
        walkMin = x - half; walkMax = x + half;
        walking = true;
    }

    private void Walk()
    {
        if (!walking || boss.enemyHealth <= 0f) return;
        if (Time.time < windUntil || Time.time < lungeUntil + 0.4f || Time.time < pauseUntil) return;
        float speed = angry ? 1.1f : 0.65f;
        var p = transform.position;
        p.x += walkDir * speed * Time.deltaTime;
        if (p.x > walkMax || p.x < walkMin)
        {
            p.x = Mathf.Clamp(p.x, walkMin, walkMax);
            walkDir = -walkDir;
            pauseUntil = Time.time + Random.Range(0.4f, 1.1f);   // a short stop at each end
        }
        transform.position = p;
        walkStep += speed * Time.deltaTime;
    }
    private float walkStep;

    /// <summary>Puts the boss's feet on the platform under it. With none close below, a ledge like the
    /// level's own platforms is placed under its feet, so a boss never floats in the air.</summary>
    public void StandOnPlatform()
    {
        standPending = false;
        if (sprite == null || sprite.sprite == null) return;
        float feet = sprite.bounds.min.y;
        float x = sprite.bounds.center.x;
        float best = float.NegativeInfinity;
        Collider2D under = null;
        foreach (var hit in Physics2D.RaycastAll(new Vector2(x, feet + 0.3f), Vector2.down, 0.9f))
        {
            var c = hit.collider;
            if (c == null || c.transform.IsChildOf(transform)) continue;
            if (c.isTrigger && !c.name.StartsWith("Platform (")) continue;   // our own look-only ledges count
            if (!c.name.StartsWith("Platform") && c.gameObject.layer != 8) continue;
            if (c.bounds.max.y > best) { best = c.bounds.max.y; under = c; }
        }
        if (under == null)
        {
            // Copy the nearest real platform of the level and slide it under the feet.
            GameObject model = null; float near = float.MaxValue;
            foreach (var c in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
            {
                if (!c.name.StartsWith("Platform") || c.isTrigger) continue;
                float d = Mathf.Abs(c.bounds.center.y - feet);
                if (d < near) { near = d; model = c.gameObject; }
            }
            float width = Mathf.Max(2.2f, sprite.bounds.size.x * 1.25f);
            if (LevelArt.IsIceLevel(SceneManager.GetActiveScene().name) && LevelArt.Get != null && LevelArt.Get.snowLedge != null)
            {
                // A snowy stone ledge from the Environment tileset, one-way like the level's platforms.
                var ledge = new GameObject("Platform (boss ledge)");
                ledge.layer = 8;
                var bounds = new Bounds(new Vector3(x, feet - 0.2f, 0f), new Vector3(width, 0.4f, 0f));
                LevelArt.Ledge(ledge.transform, bounds, sprite.sortingLayerID, sprite.sortingOrder - 1);
                var col = ledge.AddComponent<BoxCollider2D>();
                col.offset = new Vector2(x, feet - 0.2f);
                col.size = new Vector2(width, 0.4f);
                col.isTrigger = true;           // looks only: the ball passes through, never rests on it
            }
            else if (model != null)
            {
                var ledge = Instantiate(model, model.transform.parent);
                ledge.name = model.name + " (boss ledge)";
                var lc = ledge.GetComponent<Collider2D>();
                Physics2D.SyncTransforms();
                float top = lc != null ? lc.bounds.max.y - ledge.transform.position.y : 0f;
                ledge.transform.position = new Vector3(x, feet - top, ledge.transform.position.z);
            }
            best = feet;
        }
        float dy = best - feet;
        transform.position += new Vector3(0f, dy, 0f);
    }

    // ------------------------------------------------------------------ animation

    private void LateUpdate()
    {
        if (body == null || boss == null) return;
        if (standPending) FitWhenCameraSettles();
        else Walk();
        float t = Time.time + seed;

        if (!angry && boss.MaxHealth > 0f && boss.enemyHealth > 0f && boss.enemyHealth <= boss.MaxHealth * 0.5f)
        {
            angry = true;
            Juice.Text(transform.position + Vector3.up * 1.2f, "ANGRY!", new Color(1f, 0.35f, 0.3f), 1.2f);
            GameAudio.Play("stun", 0.9f, 0f);
        }

        // Idle: breathing, a gentle sway and a little hop every few seconds.
        float speed = angry ? 3.6f : 2.2f;
        float breathe = Mathf.Sin(t * speed) * (angry ? 0.05f : 0.035f);
        float hopPhase = Mathf.Repeat(t / (angry ? 2.2f : 3.4f), 1f);
        float hop = hopPhase < 0.12f ? Mathf.Sin(hopPhase / 0.12f * Mathf.PI) * 0.12f : 0f;
        Vector3 scale = new Vector3(baseScale.x * (1f - breathe * 0.6f), baseScale.y * (1f + breathe), baseScale.z);
        float angle = Mathf.Sin(t * 1.3f) * 3f;
        // Waddle while walking: rock from foot to foot.
        if (walking && Time.time >= pauseUntil && Time.time >= windUntil) angle += Mathf.Sin(walkStep * 7f) * 6f;
        Vector3 offset = new Vector3(0f, hop / Mathf.Max(0.01f, transform.lossyScale.y), 0f);
        Color colour = angry ? Color.Lerp(baseColour, new Color(1f, 0.55f, 0.55f), 0.35f + 0.15f * Mathf.Sin(t * 6f)) : baseColour;

        // Wind-up before a throw: lean back, shake, swell and glow red.
        if (Time.time < windUntil)
        {
            float k = 1f - (windUntil - Time.time) / windLength;
            angle = Mathf.Lerp(angle, -12f, k);
            offset.x += Mathf.Sin(Time.time * 60f) * 0.04f * k / Mathf.Max(0.01f, transform.lossyScale.x);
            scale *= 1f + 0.1f * k;
            colour = Color.Lerp(colour, new Color(1f, 0.35f, 0.3f), 0.6f * k * (0.6f + 0.4f * Mathf.Sin(Time.time * 25f)));
        }
        // Lunge forward as it throws.
        if (Time.time < lungeUntil)
        {
            float k = (lungeUntil - Time.time) / 0.3f;
            angle = Mathf.Lerp(angle, 14f, k);
            scale = new Vector3(scale.x * (1f + 0.15f * k), scale.y * (1f - 0.12f * k), scale.z);
        }
        // Flinch when hit: squash and flash white.
        if (Time.time < hitUntil)
        {
            float k = (hitUntil - Time.time) / 0.22f;
            scale = new Vector3(scale.x * (1f + 0.12f * k), scale.y * (1f - 0.15f * k), scale.z);
            colour = Color.Lerp(colour, Color.white, k);
        }

        // Roar (boss intro): swell, shake and flash red.
        if (Time.unscaledTime < roarUntil)
        {
            float k = (roarUntil - Time.unscaledTime) / roarLength;
            float wave = Mathf.Sin((1f - k) * Mathf.PI);
            scale *= 1f + 0.12f * wave;
            offset.x += Mathf.Sin(Time.unscaledTime * 70f) * 0.05f * wave / Mathf.Max(0.01f, transform.lossyScale.x);
            colour = Color.Lerp(colour, new Color(1f, 0.45f, 0.4f), 0.5f * wave);
        }

        Pose();
        body.localScale = scale;
        body.localPosition = basePos + offset;
        body.localRotation = Quaternion.Euler(0f, 0f, angle);
        sprite.color = colour;
    }
}

/// <summary>Brings the extra bosses of a level in once the first boss shows up.</summary>
public class BossCrew : MonoBehaviour
{
    public string crew = "";
    private bool done;

    private void Update()
    {
        if (done) return;
        EnemyManagerScript first = null;
        foreach (var e in Object.FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None))
            if (e.IsBoss && e.enemyHealth > 0f) { first = e; break; }
        if (first == null) return;
        done = true;

        var lib = Resources.Load<BossLibrary>("BossLibrary");
        if (lib == null) return;
        Rect area;
        bool hasArea = PlayArea.TryGet(out area);
        float t = LevelRecipes.Hardness(LevelProgress.CurrentLevelNumber());
        for (int i = 0; i < crew.Length; i++)
        {
            var prefab = crew[i] == 'B' ? lib.polarBear : lib.captain;
            if (prefab == null) continue;
            float side = i % 2 == 0 ? -1f : 1f;
            Vector3 at = first.transform.position + new Vector3(side * (1.7f + 0.4f * (i / 2)), -0.3f * (i / 2), 0f);
            if (hasArea) at.x = Mathf.Clamp(at.x, area.xMin + 0.6f, area.xMax - 0.6f);
            var go = Instantiate(prefab, at, Quaternion.identity, first.transform.parent);
            foreach (var e in go.GetComponentsInChildren<EnemyManagerScript>(true))
            {
                e.isPolarBear = crew[i] == 'B';
                e.isMiniBoss = crew[i] != 'B';
                e.enemyHealth = Mathf.Ceil(Mathf.Max(e.enemyHealth, first.MaxHealth * 0.6f) * (1f + 0.3f * t));
                // The captain prefab has no spear thrower of its own: give it one, with the bear's spear.
                var bearScript = lib.polarBear != null ? lib.polarBear.GetComponent<PolarBearScript>() : null;
                if (e.isMiniBoss && e.GetComponent<MiniBossScript>() == null && bearScript != null)
                {
                    var thrower = e.gameObject.AddComponent<MiniBossScript>();
                    thrower.projectileSpear = bearScript.projectileSpear;
                    thrower.damageToPlayer = bearScript.spearDamage;
                    thrower.spearSpeed = 8f;
                    thrower.shootRate = 4f + i;
                    thrower.destroySpearTimer = 5f;
                }
                if (e.GetComponent<BossLife>() == null) e.gameObject.AddComponent<BossLife>().Setup();
            }
            Juice.Text(at + Vector3.up, "ANOTHER BOSS!", new Color(1f, 0.84f, 0.25f), 1.1f);
        }
    }
}
