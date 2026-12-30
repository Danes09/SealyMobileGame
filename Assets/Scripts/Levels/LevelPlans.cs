using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Levels 17-27, "The Wild Sea": every level has one new idea (currents, wind, ice, bumpers, a baby penguin to guard,
/// boats, burning rafts, a rising tide). They share one simple scene; what is in a level is the list below.
/// Places: x is from the middle (the walls are at -2.5 and 2.5), y is above the water. Numbers at the end of a ledge,
/// a piece of ice or a boat are the penguins standing on it (their place from its middle).
/// To change a level, change its lines. To add one, add a line to Plans and a name to LevelInfo.
/// </summary>
public static class LevelPlans
{
    public const float FloorHeight = 10f, HalfWidth = 2.5f;

    public enum Kind { Ledge, ThinIce, ThickIce, ThinSheet, ThickSheet, Round, Square, Boat, FireRaft, SpikeRaft }
    public enum Special { None, Baby, Tide }

    public class Part
    {
        public Kind kind;
        public float x, y, width;
        public Vector2 slide;           // moves this far to both sides of its place
        public float speed;
        public bool breakable;          // bumpers: gone after 3 hits
        public int armour;              // of the penguins on it
        public int[] holes = new int[0];
        public float[] penguins = new float[0];

        public Part Slide(float dx, float dy, float s) { slide = new Vector2(dx, dy); speed = s; return this; }
        public Part Breakable() { breakable = true; return this; }
        public Part Armour(int n = 1) { armour = n; return this; }
    }

    public class Plan
    {
        public string how;                              // shown for a few seconds when the level starts
        public float current, wind;                     // how hard the water pushes Sealy and the wind pushes the ball
        public Special special;
        public Part[][] floors;
    }

    private static Part P(Kind k, float x, float y, float w, float[] penguins) { return new Part { kind = k, x = x, y = y, width = w, penguins = penguins }; }
    private static Part Ledge(float x, float y, float w, params float[] penguins) { return P(Kind.Ledge, x, y, w, penguins); }
    private static Part Thin(float x, float y, float w, params float[] penguins) { return P(Kind.ThinIce, x, y, w, penguins); }
    private static Part Thick(float x, float y, float w, params float[] penguins) { return P(Kind.ThickIce, x, y, w, penguins); }
    /// <summary>Ice over the whole water in five pieces, 0 is the left one. Holes: the pieces that are open.</summary>
    private static Part Sheet(Kind k, params int[] holes) { return new Part { kind = k, holes = holes }; }
    private static Part Round(float x, float y, float size) { return P(Kind.Round, x, y, size, new float[0]); }
    private static Part Square(float x, float y, float size) { return P(Kind.Square, x, y, size, new float[0]); }
    private static Part Boat(float w, params float[] penguins) { return P(Kind.Boat, 0f, 0f, w, penguins); }
    private static Part Raft(Kind k, float x, float w) { return P(k, x, 0f, w, new float[0]); }

    private static readonly Dictionary<int, Plan> Plans = new Dictionary<int, Plan>
    {
        { 17, new Plan { how = "THE WATER PUSHES YOU.\nSWIM AGAINST IT!", current = 1.7f, floors = new[] {
            new[] { Ledge(-1.75f, 1.75f, 1.5f, 0f), Ledge(1.75f, 2.9f, 1.5f, 0f) },
            new[] { Ledge(-1.75f, 3.3f, 1.5f, 0f), Ledge(1.75f, 1.75f, 1.5f, 0f), Ledge(0.1f, 3.7f, 1.1f, 0f) } } } },
        { 18, new Plan { how = "THE WIND PUSHES THE BALL.\nWATCH THE RING!", wind = 1.5f, floors = new[] {
            new[] { Ledge(-1.75f, 2.4f, 1.5f, 0f), Ledge(1.75f, 2.4f, 1.5f, 0f) },
            new[] { Ledge(0f, 3.3f, 1.7f, -0.42f, 0.42f), Ledge(-1.85f, 1.75f, 1.3f, 0f) } } } },
        { 19, new Plan { how = "STORM! WATER ONE WAY,\nWIND THE OTHER.", current = 1.7f, wind = 1.5f, floors = new[] {
            new[] { Ledge(-1.75f, 1.75f, 1.5f, 0f), Ledge(1.75f, 1.75f, 1.5f, 0f), Ledge(0f, 3.6f, 1.1f, 0f) },
            new[] { Ledge(-1.75f, 3.3f, 1.5f, 0f), Ledge(1.75f, 3.3f, 1.5f, 0f), Ledge(-1.85f, 1.6f, 1.3f, 0f).Armour() } } } },
        { 20, new Plan { how = "THIN ICE! THE BALL BREAKS IT.\nSO DO YOU, IF YOU SWIM UP FAST.", floors = new[] {
            new[] { Sheet(Kind.ThinSheet), Thin(-1.75f, 2.2f, 1.4f, 0f), Thin(1.75f, 2.2f, 1.4f, 0f) },
            new[] { Sheet(Kind.ThinSheet), Thin(0f, 3.4f, 1.3f, 0f), Ledge(-1.75f, 1.75f, 1.5f, 0f), Thin(1.75f, 2.4f, 1.4f, 0f) } } } },
        { 21, new Plan { how = "THICK ICE NEEDS 3 HITS.\nPENGUINS FALL WITH IT!", floors = new[] {
            new[] { Sheet(Kind.ThickSheet, 2), Thick(-1.7f, 2.4f, 1.5f, 0f), Thick(1.7f, 2.4f, 1.5f, 0f) },
            new[] { Sheet(Kind.ThickSheet, 0, 4), Thick(0f, 3.1f, 1.8f, -0.45f, 0.45f), Ledge(1.85f, 1.75f, 1.3f, 0f).Armour() } } } },
        { 22, new Plan { how = "SOFT BUMPERS FLING THE BALL!", floors = new[] {
            new[] { Round(0f, 2.3f, 0.95f), Round(-1f, 3.7f, 0.75f), Round(1f, 3.7f, 0.75f), Ledge(-1.9f, 1.75f, 1.2f, 0f), Ledge(1.9f, 1.75f, 1.2f, 0f) },
            new[] { Round(0.15f, 2f, 0.8f), Round(1.3f, 2f, 0.8f), Round(0.1f, 3.8f, 0.95f), Ledge(-1.9f, 3.3f, 1.2f, 0f), Ledge(1.9f, 3.3f, 1.2f, 0f), Ledge(-1.95f, 1.5f, 1.1f, 0f) } } } },
        { 23, new Plan { how = "THESE MOVE.\nTHE GLASSY ONES BREAK!", floors = new[] {
            new[] { Square(0f, 2.3f, 0.85f).Slide(1.3f, 0f, 1.1f), Round(-0.75f, 3.2f, 0.65f).Breakable(), Round(0.75f, 3.2f, 0.65f).Breakable(), Ledge(0f, 3.9f, 1.8f, -0.45f, 0.45f) },
            new[] { Round(-0.6f, 2.6f, 0.75f).Slide(0f, 0.8f, 0.9f), Round(0.6f, 2.6f, 0.75f).Slide(0f, -0.8f, 0.9f), Square(-1.35f, 3.9f, 0.6f).Breakable(), Square(1.35f, 3.9f, 0.6f).Breakable(),
                    Ledge(-1.9f, 3.1f, 1.2f, 0f), Ledge(1.9f, 3.1f, 1.2f, 0f), Ledge(-1.95f, 1.5f, 1.1f, 0f) } } } },
        { 24, new Plan { how = "HIT THE CRATES\nBEFORE THEY HIT THE BABY!", special = Special.Baby, floors = new[] {
            new[] { Ledge(-1.75f, 2.7f, 1.5f, 0f), Ledge(1.75f, 2.7f, 1.5f, 0f) } } } },
        { 25, new Plan { how = "THE BOAT IS SAFE FROM BELOW.\nHIT THEM FROM ABOVE!", floors = new[] {
            new[] { Boat(2.4f, -0.5f, 0.5f).Slide(0.7f, 0f, 0.5f) },
            new[] { Boat(2.7f, -0.75f, 0f, 0.75f).Slide(0.55f, 0f, 0.6f), Ledge(-1.85f, 3.1f, 1.3f, 0f) } } } },
        { 26, new Plan { how = "DON'T TOUCH THE RAFT.\nDIVE UNDER IT!", floors = new[] {
            new[] { Raft(Kind.FireRaft, 0f, 1.5f).Slide(1.6f, 0f, 0.9f), Ledge(-1.75f, 2.2f, 1.5f, 0f), Ledge(1.75f, 2.2f, 1.5f, 0f) },
            new[] { Raft(Kind.FireRaft, -1.3f, 1.1f).Slide(0.6f, 0f, 0.6f), Raft(Kind.SpikeRaft, 1.3f, 1.1f).Slide(0.6f, 0f, 0.6f),
                    Ledge(0f, 3.4f, 1.8f, -0.45f, 0.45f), Ledge(1.85f, 1.9f, 1.3f, 0f).Armour() } } } },
        { 27, new Plan { how = "THE TIDE IS RISING!\nREACH THE FINISH LINE.", special = Special.Tide, floors = new[] { new Part[0] } } },
    };

    public static Plan Of(int level) { Plan p; return Plans.TryGetValue(level, out p) ? p : null; }
    public static IEnumerable<int> Levels { get { return Plans.Keys; } }

    // ------------------------------------------------------------------ building

    private static GameObject leftPenguin, rightPenguin;      // hidden, copied for every penguin
    public static float Middle { get; private set; }
    public static float Water { get; private set; }

    /// <summary>Called by LevelRecipes when the level is loaded and its penguins have this level's health.</summary>
    public static void Build(Scene scene, int level)
    {
        var plan = Of(level);
        if (plan == null) return;
        var game = Object.FindFirstObjectByType<GameManagerScript>(FindObjectsInactive.Include);
        float water;
        if (game == null || !PlayArea.TryWaterTop(out water)) return;
        Rect area;
        Middle = PlayArea.TryGet(out area) ? area.center.x : 0f;
        Water = water;

        // The scene's own penguins and platforms make room; two penguins stay as models.
        leftPenguin = rightPenguin = null;
        foreach (var e in Object.FindObjectsByType<EnemyManagerScript>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var mover = e.GetComponentInParent<EnemyMovementScript>(true);
            var root = mover != null ? mover.gameObject : e.gameObject;
            if (root.name.StartsWith("TestEnemy1") && leftPenguin == null) leftPenguin = root;
            else if (root.name.StartsWith("TestEnemy2") && rightPenguin == null) rightPenguin = root;
            root.SetActive(false);
        }
        foreach (var c in Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.name.StartsWith("Platform")) c.gameObject.SetActive(false);

        var roots = new List<GameObject>();
        var needed = new List<int>();
        int penguins = 0;
        for (int f = 0; f < plan.floors.Length; f++)
        {
            var root = new GameObject("Floor " + (f + 1));
            root.transform.position = new Vector3(Middle, water + f * FloorHeight, 0f);
            foreach (var part in plan.floors[f])
            {
                Make(root.transform, part);
                penguins += part.penguins.Length;
                // The ball starts beside the boat, not on it.
                var ball = f == 0 && part.kind == Kind.Boat ? Object.FindFirstObjectByType<BouncingBall>() : null;
                if (ball != null) ball.transform.position = new Vector3(Middle - 2f, ball.transform.position.y, ball.transform.position.z);
            }
            root.SetActive(f == 0);
            roots.Add(root);
            needed.Add(penguins);
        }

        var steps = game.GetComponent<CameraControlScript>().levelLayers;
        steps.Clear();
        for (int f = 1; f < roots.Count; f++)
        {
            var step = new LevelProgression { endPointsToProgress = needed[f - 1] };
            step.prevLevelObjects.Add(roots[f - 1]);
            step.levelObjects.Add(roots[f]);
            steps.Add(step);
        }
        game.gameEndCondition = plan.special == Special.None ? penguins : 1;

        if (plan.special == Special.Baby)
        {
            foreach (var e in roots[0].GetComponentsInChildren<EnemyManagerScript>(true)) { e.enemyValue = 0; e.respawnThisEnemy = true; e.stopResOnTufFull = false; }
            new GameObject("Baby Penguin").AddComponent<BabyPenguin>().transform.position = roots[0].transform.position;
        }
        if (plan.special == Special.Tide) roots[0].AddComponent<RisingTide>();
        if (plan.current > 0f || plan.wind > 0f) new GameObject("Flow").AddComponent<Flow>().Set(plan.current, plan.wind);
        new GameObject("Level Hint").AddComponent<HowTo>().text = plan.how;
    }

    /// <summary>Makes one part under a floor. Its place is measured from the floor's middle at the water.</summary>
    public static GameObject Make(Transform floor, Part p)
    {
        if (p.kind == Kind.ThinSheet || p.kind == Kind.ThickSheet)
        {
            var sheet = new GameObject(p.kind.ToString());
            sheet.transform.SetParent(floor, false);
            for (int i = 0; i < 5; i++)
                if (System.Array.IndexOf(p.holes, i) < 0) Ice.Tile(sheet.transform, i - 2f, p.kind == Kind.ThickSheet);
            return sheet;
        }

        var go = new GameObject(p.kind.ToString());
        go.transform.SetParent(floor, false);
        go.transform.localPosition = new Vector3(p.x, p.y, 0f);
        float deck = 0f;
        switch (p.kind)
        {
            case Kind.Ledge: Block(go.transform, p.width); break;
            case Kind.ThinIce: case Kind.ThickIce: go.AddComponent<Ice>().Ledge(p.width, p.kind == Kind.ThickIce); break;
            case Kind.Round: case Kind.Square: go.AddComponent<Bumper>().Set(p.width, p.kind == Kind.Round, p.breakable); break;
            case Kind.Boat: deck = go.AddComponent<Boat>().Set(p.width); break;
            case Kind.FireRaft: case Kind.SpikeRaft: go.AddComponent<Raft>().Set(p.width, p.kind == Kind.FireRaft); break;
        }
        // On a ledge at the wall they stand near the open edge, where a ball from below can reach them.
        bool ledge = p.kind == Kind.Ledge || p.kind == Kind.ThinIce || p.kind == Kind.ThickIce;
        float edge = ledge && Mathf.Abs(p.x) > 1.2f ? -Mathf.Sign(p.x) * Mathf.Clamp(p.width * 0.5f - 0.4f, 0f, 0.32f) : 0f;
        foreach (float x in p.penguins) Penguin(go.transform, new Vector2(x + edge, deck), p.armour);
        if (p.slide.sqrMagnitude > 0f) go.AddComponent<Slider2D>().Set(p.slide, p.speed);
        return go;
    }

    // A snowy stone ledge; its top is at the part's place.
    private static void Block(Transform parent, float width)
    {
        const float thick = 0.24f;
        var at = parent.position + Vector3.down * thick * 0.5f;
        var box = Solid(parent, "Block", new Vector2(0f, -thick * 0.5f));
        box.AddComponent<BoxCollider2D>().size = new Vector2(width, thick);
        LevelArt.Ledge(parent, new Bounds(at, new Vector3(width, thick, 0f)), 0, 1);
    }

    /// <summary>Something the ball bounces off, on the same layer as the walls.</summary>
    public static GameObject Solid(Transform parent, string name, Vector2 at)
    {
        var go = new GameObject(name) { layer = LayerMask.NameToLayer("Wall") };
        go.transform.SetParent(parent, false);
        go.transform.localPosition = at;
        return go;
    }

    /// <summary>A picture from Resources/LevelParts, this wide.</summary>
    public static SpriteRenderer Picture(Transform parent, string name, Vector2 at, float width, int order)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(parent, false);
        r.transform.localPosition = at;
        r.sprite = Resources.Load<Sprite>("LevelParts/" + name);
        if (r.sprite != null) r.transform.localScale = Vector3.one * (width / r.sprite.bounds.size.x);
        r.sortingOrder = order;
        return r;
    }

    /// <summary>A penguin with its feet at this place of the part.</summary>
    public static EnemyManagerScript Penguin(Transform part, Vector2 feet, int armour)
    {
        Vector3 at = part.TransformPoint(feet);
        // The left one throws its crates to the right, the right one to the left.
        var model = (at.x < Middle && leftPenguin != null) || rightPenguin == null ? leftPenguin : rightPenguin;
        if (model == null) return null;
        var go = Object.Instantiate(model, part);
        go.name = "Penguin";
        foreach (var m in go.GetComponentsInChildren<EnemyMovementScript>(true)) m.enabled = false;
        var e = go.GetComponentInChildren<EnemyManagerScript>(true);
        go.transform.position += new Vector3(at.x - e.transform.position.x, at.y - EnemySize.Feet(e.transform), 0f);
        e.enemyArmorHP = armour;
        e.enemyValue = 1;
        go.SetActive(true);
        return e;
    }

    /// <summary>Sealy swims and falls through these; the scripts decide what happens, not the physics.</summary>
    public static void PassSealy(GameObject solid)
    {
        var sealy = PlayerMovement.FindMain();
        if (sealy == null) return;
        foreach (var a in solid.GetComponentsInChildren<Collider2D>(true))
            foreach (var b in sealy.GetComponentsInChildren<Collider2D>(true))
                Physics2D.IgnoreCollision(a, b, true);
    }

    /// <summary>Pieces that fly apart and fall.</summary>
    public static void Shatter(Vector3 at, float width, Color colour, int pieces)
    {
        for (int i = 0; i < pieces; i++)
        {
            var s = Picture(null, "shard", (Vector2)at + new Vector2(Random.Range(-0.5f, 0.5f) * width, Random.Range(-0.1f, 0.1f)), Random.Range(0.16f, 0.3f), 48);
            s.color = colour;
            s.gameObject.AddComponent<FallingBit>();
        }
    }

    private class FallingBit : MonoBehaviour
    {
        private Vector2 v; private float spin, age; private SpriteRenderer r;
        private void Start() { v = new Vector2(Random.Range(-2.2f, 2.2f), Random.Range(1.5f, 4.5f)); spin = Random.Range(-500f, 500f); r = GetComponent<SpriteRenderer>(); }
        private void Update()
        {
            age += Time.deltaTime;
            v.y -= 12f * Time.deltaTime;
            transform.position += (Vector3)(v * Time.deltaTime);
            transform.Rotate(0f, 0f, spin * Time.deltaTime);
            var c = r.color; c.a = Mathf.Clamp01((0.9f - age) * 3f); r.color = c;
            if (age > 0.9f) Destroy(gameObject);
        }
    }

    // One line about the new idea, after the level's name is gone.
    private class HowTo : MonoBehaviour
    {
        public string text;
        private IEnumerator Start()
        {
            yield return new WaitForSeconds(2.8f);
            var cam = Camera.main;
            // In the water, where it covers no penguin.
            if (cam != null) Juice.Hint(new Vector3(cam.transform.position.x, Water - 1.9f, 0f), text, Color.white, 0.72f, 4.5f);
        }
    }
}

/// <summary>Moves a part to both sides of its place, slowing down before it turns.</summary>
public class Slider2D : MonoBehaviour
{
    private Vector3 home, slide;
    private float rate, phase;

    public void Set(Vector2 to, float speed)
    {
        home = transform.localPosition;
        slide = to;
        rate = speed / Mathf.Max(0.1f, to.magnitude);
    }

    private void Update()
    {
        phase += Time.deltaTime * rate;
        transform.localPosition = home + slide * Mathf.Sin(phase);
    }
}
