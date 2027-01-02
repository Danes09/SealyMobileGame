using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.U2D.IK;

/// <summary>
/// Shows the seal in play as a puppet: the team's boned art with IK on the flippers and tail (Resources/Seals/...Rig, made by
/// Sealy Bounce > Puppets). The old picture in the level is hidden and the puppet sits in the same place, so the squish, the
/// colours and the hit flashes keep working. Its Animator mixes Idle and Swim by how fast the seal goes, and plays Hit when stunned.
/// </summary>
public class SealLook : MonoBehaviour
{
    // Where each puppet's middle and head are, in its own units, and the size that matches the old pictures.
    private class Fit
    {
        public float scale, up;                 // up: a little higher than the middle of the old picture
        public Vector2 middle, head;            // head: the middle of its circle
        public float headSize;                  // half as wide as the head
        public string headBone, headPicture;
    }

    private static Fit FitOf(Seals.Kind k)
    {
        switch (k)
        {
            case Seals.Kind.Secelia: return new Fit { scale = 1f, up = 0.4f, middle = new Vector2(-0.01f, 2.92f), head = new Vector2(-0.01f, 3.79f), headSize = 1.21f, headBone = "Head", headPicture = "Body" };
            case Seals.Kind.Tuf: return new Fit { scale = 1.12f, up = 0.4f, middle = new Vector2(0f, 2.74f), head = new Vector2(0f, 3.4f), headSize = 1.17f, headBone = "Head_1", headPicture = "Head" };
            default: return new Fit { scale = 0.41f, up = 0f, middle = new Vector2(0f, 6.7f), head = new Vector2(0f, 9.35f), headSize = 2.95f, headBone = "Head_1", headPicture = "Head" };
        }
    }

    private static readonly int Speed = Animator.StringToHash("Speed"), HitNow = Animator.StringToHash("Hit");

    private SpriteRenderer[] hidden;
    private PlayerMovement move;
    private Animator puppet;
    private Transform headBone;
    private Vector3 hatAt;
    private Quaternion headRest;
    private float hatSize, speed;
    private bool wasStunned;

    /// <summary>The picture with the head on it.</summary>
    public SpriteRenderer HeadPicture { get; private set; }

    // New Sealy.prefab also has a puppet of its own (SealPuppetManager), without hats and only for Sealy. Two would be drawn on top
    // of each other, and that one takes energy for every wall Sealy bounces off. This runs before anything looks for the picture.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void OnePuppet()
    {
        SceneManager.sceneLoaded += (scene, mode) =>
        {
            if (!scene.name.StartsWith("GameLevel")) return;
            foreach (var other in FindObjectsByType<SealPuppetManager>(FindObjectsInactive.Include, FindObjectsSortMode.None)) other.gameObject.SetActive(false);
        };
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => Apply(scene);
        Apply(SceneManager.GetActiveScene());
    }

    private static void Apply(Scene scene)
    {
        if (!scene.name.StartsWith("GameLevel")) return;
        var player = PlayerMovement.FindMain();
        if (player == null || player.GetComponentInChildren<SealLook>(true) != null) return;
        var rig = Resources.Load<GameObject>("Seals/" + Seals.Current + "Rig");
        if (rig == null) { Debug.LogError("[SealLook] no puppet for " + Seals.Current); return; }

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
        look.Build(rig, body.sharedMaterial, FitOf(Seals.Current));
    }

    private void Build(GameObject rig, Material material, Fit fit)
    {
        transform.localScale = Vector3.one * fit.scale;
        transform.localPosition = new Vector3(-fit.middle.x * fit.scale, fit.up - fit.middle.y * fit.scale, 0f);
        var go = Instantiate(rig, transform);
        go.transform.localPosition = Vector3.zero;
        puppet = go.GetComponent<Animator>();
        puppet.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        go.GetComponent<IKManager2D>().alwaysUpdate = true;
        foreach (var r in go.GetComponentsInChildren<SpriteRenderer>(true))
        {
            r.sharedMaterial = material;
            if (r.name == fit.headPicture) HeadPicture = r;
        }
        // Read while the puppet is still in the pose it was drawn in.
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            if (t.name == fit.headBone && t.GetComponent<SpriteRenderer>() == null) headBone = t;
        headRest = Quaternion.Inverse(Quaternion.Inverse(transform.rotation) * headBone.rotation);
        hatAt = headBone.InverseTransformPoint(transform.TransformPoint(fit.head));
        hatSize = fit.headSize;
    }

    /// <summary>The hat hangs on the head bone, so it nods and tilts with the head. No item takes it off.</summary>
    public void Wear(Cosmetics.Item hat) { Hats.Wear(headBone, hatAt, headRest, hatSize, 20, HeadPicture, hat); }

    private void LateUpdate()
    {
        foreach (var s in hidden) if (s != null && s.enabled) s.enabled = false;
        if (puppet == null || move == null) return;
        bool stunned = move.Stunned;
        if (stunned && !wasStunned) puppet.SetTrigger(HitNow);
        wasStunned = stunned;
        // While she shoots through the air the flippers lie along her body, as in the calm pose.
        float want = stunned || move.Dashing ? 0f : Mathf.Clamp01(move.MoveVelocity.magnitude / 3.2f);
        speed = Mathf.Lerp(speed, want, 1f - Mathf.Exp(-10f * Time.deltaTime));
        puppet.SetFloat(Speed, speed);
        puppet.speed = stunned ? 1f : Mathf.Lerp(1f, 1.35f, Mathf.Clamp01(move.MoveVelocity.magnitude / 5f));
    }
}
