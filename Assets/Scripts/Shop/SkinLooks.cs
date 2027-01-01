using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Puts the equipped ball skin and trail on the ball. Added to the ball by BouncingBall.
/// The ball keeps its size: the drawn skin is scaled to the original sprite.
/// </summary>
public class BallSkin : MonoBehaviour
{
    private SpriteRenderer body;
    private Sprite original;
    private Cosmetics.Item skin, trailItem;
    private TrailRenderer trail;
    private float sprinkleTimer;
    private readonly List<SpriteRenderer> sprinkles = new List<SpriteRenderer>();
    private Vector3 lastPos;

    private void Start()
    {
        body = GetComponentInChildren<SpriteRenderer>();
        if (body != null) original = body.sprite;
        Apply();
        Cosmetics.Changed += Apply;
        lastPos = transform.position;
    }

    private void OnDestroy()
    {
        Cosmetics.Changed -= Apply;
        foreach (var s in sprinkles) if (s != null) Destroy(s.gameObject);
    }

    private void Apply()
    {
        if (body == null || original == null) return;
        skin = Cosmetics.Equipped(Cosmetics.Kind.Ball);
        if (skin.pattern == Cosmetics.Pattern.Original) body.sprite = original;
        else
        {
            // Same world size as the original ball sprite.
            float diameter = Mathf.Max(original.rect.width, original.rect.height) / original.pixelsPerUnit;
            body.sprite = Cosmetics.BallSprite(skin, 128f / diameter);
        }

        trailItem = Cosmetics.Equipped(Cosmetics.Kind.Trail);
        bool on = trailItem.unlock != Cosmetics.Unlock.Free;
        if (on && trail == null)
        {
            // On its own child: the ball may already have a renderer, and one object can hold only one.
            var holder = new GameObject("BallTrail");
            holder.transform.SetParent(transform, false);
            trail = holder.AddComponent<TrailRenderer>();
            trail.material = TrailMaterial();
            trail.time = 0.35f;
            trail.minVertexDistance = 0.05f;
            trail.numCapVertices = 4;
            trail.sortingOrder = body.sortingOrder - 1;
            trail.sortingLayerID = body.sortingLayerID;
        }
        if (trail != null)
        {
            trail.enabled = on;
            float width = (original.rect.width / original.pixelsPerUnit) * body.transform.lossyScale.x * 0.8f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, width), new Keyframe(1f, 0f));
            trail.colorGradient = MakeGradient(trailItem);
        }
    }

    public static Gradient MakeGradient(Cosmetics.Item item)
    {
        var g = new Gradient();
        if (item.pattern == Cosmetics.Pattern.Rainbow)
        {
            g.SetKeys(new[] { new GradientColorKey(Color.red, 0f), new GradientColorKey(Color.yellow, 0.25f), new GradientColorKey(Color.green, 0.5f), new GradientColorKey(Color.cyan, 0.75f), new GradientColorKey(new Color(0.6f, 0.3f, 1f), 1f) },
                      new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        }
        else
        {
            g.SetKeys(new[] { new GradientColorKey(item.colourA, 0f), new GradientColorKey(item.colourB, 1f) },
                      new[] { new GradientAlphaKey(0.85f * item.colourA.a, 0f), new GradientAlphaKey(0f, 1f) });
        }
        return g;
    }

    private static Material trailMat;

    public static Material TrailMaterial()
    {
        if (trailMat == null)
        {
            trailMat = Resources.Load<Material>("SealyTrail");
            if (trailMat == null) trailMat = new Material(Shader.Find("Sprites/Default"));
        }
        return trailMat;
    }

    private void Update()
    {
        if (trail != null && trail.enabled && trailItem.pattern == Cosmetics.Pattern.Rainbow)
            trail.startColor = Cosmetics.ColourNow(trailItem);

        // Bubbles, stars and gold dust also drop little sprites behind the ball.
        bool sprinkle = trail != null && trail.enabled && (trailItem.pattern == Cosmetics.Pattern.Galaxy || trailItem.pattern == Cosmetics.Pattern.Gold);
        float moved = Vector3.Distance(transform.position, lastPos);
        lastPos = transform.position;
        if (sprinkle && moved > 0.01f)
        {
            sprinkleTimer -= Time.deltaTime;
            if (sprinkleTimer <= 0f) { sprinkleTimer = 0.05f; Sprinkle(); }
        }
        for (int i = sprinkles.Count - 1; i >= 0; i--)
        {
            var s = sprinkles[i];
            if (s == null) { sprinkles.RemoveAt(i); continue; }
            var c = s.color;
            c.a -= Time.deltaTime * 1.6f;
            s.color = c;
            s.transform.position += Vector3.up * Time.deltaTime * 0.3f;
            if (c.a <= 0f) { Destroy(s.gameObject); sprinkles.RemoveAt(i); }
        }
    }

    private void Sprinkle()
    {
        var config = Resources.Load<JuiceConfig>("SealyJuiceConfig");
        if (config == null) return;
        var go = new GameObject("TrailSprinkle");
        go.transform.position = transform.position + (Vector3)(Random.insideUnitCircle * 0.2f);
        go.transform.localScale = Vector3.one * Random.Range(0.12f, 0.22f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = trailItem.pattern == Cosmetics.Pattern.Gold ? config.star : config.bubble;
        sr.color = Color.Lerp(trailItem.colourA, trailItem.colourB, Random.value);
        sr.sortingOrder = body.sortingOrder - 1;
        sprinkles.Add(sr);
    }
}

/// <summary>
/// Tints Sealy in the equipped colour. Creates itself and finds Sealy in every level.
/// </summary>
public class SealySkin : MonoBehaviour
{
    private Cosmetics.Item skin;
    private SpriteRenderer[] sprites;
    private PlayerMovement move;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => AttachSoon();
        AttachSoon();
    }

    private static void AttachSoon()
    {
        var player = PlayerManagerScript.Instance != null ? PlayerManagerScript.Instance : Object.FindFirstObjectByType<PlayerManagerScript>();
        if (player != null && player.GetComponent<SealySkin>() == null) player.gameObject.AddComponent<SealySkin>();
        // Squishy jelly look goes on the body that moves (it has the Rigidbody2D).
        var move = Object.FindFirstObjectByType<PlayerMovement>();
        if (move != null && move.GetComponent<SquishySealy>() == null) move.gameObject.AddComponent<SquishySealy>();
    }

    private void Start()
    {
        // The pictures can sit on the moving body rather than under PlayerManager, so look from the top of the player.
        move = GetComponentInParent<PlayerMovement>() ?? GetComponentInChildren<PlayerMovement>(true) ?? Object.FindFirstObjectByType<PlayerMovement>();
        var top = move != null ? move.transform.root : transform.root;
        sprites = System.Array.FindAll(top.GetComponentsInChildren<SpriteRenderer>(true), r => r.name != Hats.Name);
        Apply();
        gameObject.AddComponent<SwimTrail>();
        Cosmetics.Changed += Apply;
    }

    private void OnDestroy() { Cosmetics.Changed -= Apply; }

    private void Apply()
    {
        skin = Cosmetics.Equipped(Cosmetics.Kind.Sealy);
        Tint(Cosmetics.ColourNow(skin));
        WearHats();
        CancelInvoke("WearHats");
        Invoke("WearHats", 0.6f);   // again once the animator has picked which Sealy pictures are showing
    }

    // The worn hat goes on the Sealy pictures that are actually showing: every visible head part
    // of the rigged Sealy, or else the biggest visible picture (the simple Sealy's PlayerSprite).
    private void WearHats()
    {
        if (sprites == null) return;
        var hat = Cosmetics.Equipped(Cosmetics.Kind.Hat);
        var look = (move != null ? move.transform : transform).GetComponentInChildren<SealLook>();
        if (look != null) { look.Wear(hat); return; }
        foreach (var s in sprites) if (s != null) Hats.Wear(s, null);
        SpriteRenderer body = null;
        bool anyHead = false;
        foreach (var s in sprites)
        {
            if (s == null || !s.enabled || !s.gameObject.activeInHierarchy || s.sprite == null || s.color.a < 0.05f) continue;
            if (s.name.Contains("Head")) { Hats.Wear(s, hat, true); anyHead = true; }
            else if (body == null || s.name == "PlayerSprite" || (body.name != "PlayerSprite" && s.bounds.size.sqrMagnitude > body.bounds.size.sqrMagnitude)) body = s;
        }
        if (!anyHead && body != null) Hats.Wear(body, hat);
    }

    private void Tint(Color c)
    {
        if (sprites == null) return;
        foreach (var s in sprites)
            if (s != null) s.color = new Color(c.r, c.g, c.b, s.color.a);
    }

    private void LateUpdate()
    {
        if (skin != null && skin.pattern == Cosmetics.Pattern.Rainbow) Tint(Cosmetics.ColourNow(skin));
    }
}
