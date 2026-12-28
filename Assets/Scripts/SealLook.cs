using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Shows the chosen seal in a level. Sealy keeps the pictures in the level; for Secelia and Tuf those are hidden and their own
/// body, tail and flippers (the team's art, in Resources/Seals) are put in the same place, so the squish, hats, colours and hit
/// flashes keep working. The flippers and tail flap like in the team's swim animation, faster when the seal swims faster.
/// A finished puppet can replace this later: save it as Resources/Seals/SeceliaRig (or TufRig) and it is used instead of the parts.
/// </summary>
public class SealLook : MonoBehaviour
{
    public const string BodyName = "Seal Body";

    private SpriteRenderer[] hidden;
    private Transform left, right, tail;
    private PlayerMovement move;
    private float phase;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => Apply(scene);
        Apply(SceneManager.GetActiveScene());
    }

    private static void Apply(Scene scene)
    {
        if (!scene.name.StartsWith("GameLevel") || Seals.Is(Seals.Kind.Sealy)) return;
        var player = PlayerMovement.FindMain();
        if (player == null || player.GetComponentInChildren<SealLook>(true) != null) return;

        // Sealy's own picture: the biggest one showing.
        SpriteRenderer body = null;
        var all = player.GetComponentsInChildren<SpriteRenderer>(true);
        foreach (var s in all)
            if (s.enabled && s.gameObject.activeInHierarchy && s.sprite != null
                && (body == null || s.bounds.size.sqrMagnitude > body.bounds.size.sqrMagnitude)) body = s;
        if (body == null) return;

        var go = new GameObject("Seal Look");
        go.transform.SetParent(body.transform, false);
        var group = go.AddComponent<SortingGroup>();
        group.sortingLayerID = body.sortingLayerID;
        group.sortingOrder = body.sortingOrder;
        var look = go.AddComponent<SealLook>();
        look.move = player;
        look.hidden = all;
        look.Build(body.sharedMaterial);
    }

    private void Build(Material material)
    {
        var rig = Resources.Load<GameObject>("Seals/" + Seals.Current + "Rig");
        if (rig != null) { Instantiate(rig, transform); return; }
        // Places measured from the team's parts sheet and swim animation, 100 pixels to a unit.
        transform.localPosition = new Vector3(0f, 0.4f, 0f);
        if (Seals.Is(Seals.Kind.Tuf))
        {
            transform.localScale = Vector3.one * 0.96f;
            left = Part("Flipper Left", "tuf_flipper_left", new Vector2(-1.22f, -0.165f), new Vector2(0.745f, 0.812f), 0, material);
            right = Part("Flipper Right", "tuf_flipper_right", new Vector2(1.18f, -0.095f), new Vector2(0.297f, 0.836f), 0, material);
            Part(BodyName, "tuf_body", Vector2.zero, new Vector2(0.5f, 0.5f), 1, material);
            tail = Part("Tail", "tuf_tail", new Vector2(-0.056f, -1.96f), new Vector2(0.573f, 0.801f), 2, material);
            return;
        }
        left = Part("Flipper Left", "secelia_flipper_left", new Vector2(-0.87f, 0.05f), new Vector2(0.685f, 0.94f), 0, material);
        right = Part("Flipper Right", "secelia_flipper_right", new Vector2(0.89f, 0.05f), new Vector2(0.337f, 0.933f), 0, material);
        Part(BodyName, "secelia_body", Vector2.zero, new Vector2(0.5f, 0.5f), 1, material);
        tail = Part("Tail", "secelia_tail", new Vector2(0f, -1.42f), new Vector2(0.5f, 1f), 2, material);
    }

    private Transform Part(string name, string file, Vector2 at, Vector2 pivot, int order, Material material)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(transform, false);
        r.transform.localPosition = at;
        var tex = Resources.Load<Texture2D>("Seals/" + file);
        if (tex != null) r.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, 100f, 0, SpriteMeshType.FullRect);
        r.sharedMaterial = material;
        r.sortingOrder = order;
        return r.transform;
    }

    private void LateUpdate()
    {
        foreach (var s in hidden) if (s != null && s.enabled) s.enabled = false;
        if (tail == null || move == null) return;
        float speed = move.MoveVelocity.magnitude;
        bool still = move.Stunned;
        phase += Time.deltaTime * (still ? 0f : Mathf.Lerp(2.2f, 11f, speed / 5f));
        float size = move.Dashing ? 0.25f : Mathf.Lerp(0.35f, 1f, speed / 3f);
        float flap = Mathf.Sin(phase) * size;
        // Flippers swing out further than in; while she shoots through the air they lie back along her body.
        right.localRotation = Quaternion.Euler(0f, 0f, move.Dashing ? -12f : 14f * size + flap * 34f);
        left.localRotation = Quaternion.Euler(0f, 0f, move.Dashing ? 12f : -14f * size - flap * 34f);
        tail.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase - 0.6f) * 28f * size);
    }
}
