using UnityEngine;

/// <summary>
/// What a boned penguin does when something happens to it: it flinches and shows its hurt face when the ball hits,
/// and the one with a spear jabs when the ball comes close. Jabs are only for show, they hurt nobody.
/// Crate penguins move with PenguinPuppetManager, spear penguins with the clips in Animation/Puppets.
/// Connected by Sealy Bounce > Puppets > Connect penguins.
/// </summary>
public class PenguinPuppet : MonoBehaviour
{
    public PenguinPuppetManager manager;    // crate penguins
    public Animator animator;               // spear penguins
    public SpriteRenderer face, hurtFace;
    public ObjectSpawner crates;            // its crates fly to this side: the puppet turns the same way
    public GameObject oldPicture;           // some levels switch a penguin's picture off: the puppet goes with it

    private const float HurtTime = 0.4f, JabReach = 1.5f, JabPause = 1.6f;
    private static readonly int HitNow = Animator.StringToHash("Hit"), AttackNow = Animator.StringToHash("Attack");

    private float hurtLeft, nextJab;
    private Transform ball;

    public bool Hurt { get { return hurtLeft > 0f; } }
    public int Jabs { get; private set; }

    private void Awake()
    {
        if (crates != null)
        {
            var s = transform.localScale;
            transform.localScale = new Vector3(Mathf.Abs(s.x) * (crates.ThrowsRight ? -1f : 1f), s.y, s.z);
        }
        if (oldPicture != null && !oldPicture.activeSelf) { gameObject.SetActive(false); return; }
        // A copy can be made of a penguin that is just being hit.
        ShowHurt(false);
    }

    /// <summary>Hit by the ball or a power: it leans away from the ball.</summary>
    public void Hit()
    {
        hurtLeft = HurtTime;
        ShowHurt(true);
        if (manager != null)
        {
            float side = FindBall() && ball.position.x > transform.position.x ? -1f : 1f;
            manager.PlayHitReaction(side * Mathf.Sign(transform.lossyScale.x));
        }
        if (animator != null) animator.SetTrigger(HitNow);
    }

    /// <summary>Beaten: the hurt face stays on while it falls.</summary>
    public void Beaten() { ShowHurt(true); }

    private void ShowHurt(bool on)
    {
        if (face == null || hurtFace == null) return;
        face.enabled = !on;
        hurtFace.enabled = on;
    }

    private void Update()
    {
        if (hurtLeft > 0f)
        {
            hurtLeft -= Time.deltaTime;
            if (hurtLeft <= 0f) ShowHurt(false);
        }
        if (animator == null || Hurt || Time.time < nextJab) return;
        if (!FindBall()) { nextJab = Time.time + 1f; return; }
        if (Vector2.Distance(ball.position, transform.position) < JabReach) Jab();
    }

    /// <summary>One jab with the spear.</summary>
    public void Jab()
    {
        if (animator == null || Hurt) return;
        nextJab = Time.time + JabPause;
        Jabs++;
        animator.SetTrigger(AttackNow);
    }

    private bool FindBall()
    {
        if (ball != null) return true;
        var found = FindFirstObjectByType<BouncingBall>();
        if (found != null) ball = found.transform;
        return found != null;
    }
}
