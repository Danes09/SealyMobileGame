using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The worn underwater trail: small pictures and sometimes a ribbon behind the seal's tail while it swims.
/// The free one is the team's own bubbles (SealWaterParticleSpawner), which rest while another trail is worn.
/// Added to the player by SealySkin.
/// </summary>
public class SwimTrail : MonoBehaviour
{
    private const float PerMetre = 3.6f;
    private PlayerMovement player;
    private SealWaterParticleSpawner bubbles;
    private ParticleSystem bits;
    private TrailRenderer ribbon;
    private Cosmetics.Item item;

    public int Showing { get { return bits != null ? bits.particleCount : 0; } }
    /// <summary>Points in the ribbon now, 0 without one.</summary>
    public int RibbonPoints { get { return ribbon != null ? ribbon.positionCount : 0; } }
    private float toDrop;

    private void Start()
    {
        player = PlayerMovement.FindMain();
        if (player != null) bubbles = player.transform.root.GetComponentInChildren<SealWaterParticleSpawner>(true);
        Apply();
        Cosmetics.Changed += Apply;
    }

    private void OnDestroy()
    {
        Cosmetics.Changed -= Apply;
        Clear();
    }

    private void Clear()
    {
        if (bits != null) Destroy(bits.gameObject);
        if (ribbon != null) Destroy(ribbon.gameObject);
        bits = null; ribbon = null;
    }

    private void Apply()
    {
        item = Cosmetics.Equipped(Cosmetics.Kind.Swim);
        bool own = item.unlock != Cosmetics.Unlock.Free || item.season != null;
        if (bubbles != null) bubbles.enabled = !own;
        Clear();
        if (!own || player == null) return;

        // Not under the tail but following it: the seal's turning and squishing must not turn and squish the pieces.
        var go = new GameObject("Swim Trail");
        go.transform.position = Tail.position;
        bits = go.AddComponent<ParticleSystem>();
        bits.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = bits.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.35f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.32f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = Colours(item);
        main.gravityModifier = -0.015f;
        main.maxParticles = 80;
        var emission = bits.emission;
        emission.enabled = false;           // dropped by Update, by the metre
        var shape = bits.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.12f;
        var size = bits.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f)));
        var turn = bits.rotationOverLifetime;
        turn.enabled = true;
        turn.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = MaterialFor(item.picture);
        r.sortingOrder = -1;
        bits.Play();

        if (!item.ribbon) return;
        // On its own object: one object can hold only one renderer.
        var band = new GameObject("Swim Ribbon");
        band.transform.position = Tail.position;
        ribbon = band.AddComponent<TrailRenderer>();
        ribbon.sharedMaterial = BallSkin.TrailMaterial();
        ribbon.time = 0.55f;
        ribbon.minVertexDistance = 0.06f;
        ribbon.numCapVertices = 5;
        ribbon.numCornerVertices = 3;
        ribbon.widthCurve = new AnimationCurve(new Keyframe(0f, 0.32f), new Keyframe(1f, 0f));
        ribbon.colorGradient = BallSkin.MakeGradient(item);
        ribbon.sortingOrder = -1;
        ribbon.emitting = false;
    }

    private Transform Tail { get { return bubbles != null && bubbles.SpawnPoint != null ? bubbles.SpawnPoint : player.transform; } }

    private static ParticleSystem.MinMaxGradient Colours(Cosmetics.Item item)
    {
        if (item.pattern != Cosmetics.Pattern.Rainbow && item.pattern != Cosmetics.Pattern.Candy) return new ParticleSystem.MinMaxGradient(item.colourA, item.colourB);
        // Every piece its own bright colour.
        var g = new Gradient { mode = GradientMode.Fixed };
        Color[] c = { new Color(1f, 0.45f, 0.45f), new Color(1f, 0.85f, 0.3f), new Color(0.5f, 0.95f, 0.5f), new Color(0.4f, 0.85f, 1f), new Color(1f, 0.55f, 0.85f) };
        var keys = new GradientColorKey[c.Length];
        for (int i = 0; i < c.Length; i++) keys[i] = new GradientColorKey(c[i], (i + 1f) / c.Length);
        g.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
    }

    private void LateUpdate()
    {
        if (bits == null || player == null) return;
        // The same rule as the team's bubbles: only while really swimming under water.
        bool swimming = !player.inAir && !player.Floating && player.SwimVelocity.magnitude > 0.35f;
        bits.transform.position = Tail.position;
        if (ribbon != null) { ribbon.transform.position = Tail.position; ribbon.emitting = swimming; }
        if (!swimming) { toDrop = 0f; return; }
        toDrop += player.SwimVelocity.magnitude * Time.deltaTime * PerMetre;
        int n = Mathf.FloorToInt(toDrop);
        if (n <= 0) return;
        toDrop -= n;
        bits.Emit(Mathf.Min(n, 4));
    }

    // ------------------------------------------------------------------ pictures

    private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

    private static Material MaterialFor(string picture)
    {
        Material m;
        if (materials.TryGetValue(picture, out m) && m != null) return m;
        m = new Material(BallSkin.TrailMaterial());
        var s = Picture(picture);
        if (s != null) m.mainTexture = s.texture;
        materials[picture] = m;
        return m;
    }

    private static readonly Dictionary<string, Sprite> pictures = new Dictionary<string, Sprite>();

    public static Sprite Picture(string name)
    {
        Sprite s;
        if (pictures.TryGetValue(name, out s) && s != null) return s;
        var config = Resources.Load<JuiceConfig>("SealyJuiceConfig");
        var theme = SealyUITheme.Current;
        if (name == "bubble" && config != null) s = config.bubble;
        else if (name == "star" && config != null) s = config.star;
        else if (name == "coin" && theme != null) s = theme.coin;
        else
        {
            var tex = Resources.Load<Texture2D>("Swim/" + name);
            if (tex != null) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
        pictures[name] = s;
        return s;
    }
}
