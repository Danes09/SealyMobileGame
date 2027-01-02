using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.U2D.Animation;
using UnityEngine.U2D.IK;

/// <summary>Self-test part "puppets": each seal is a boned puppet that swims, rests and gets hit, with its IK working.</summary>
public partial class SealySelfTest
{
    private static IEnumerator PuppetPart()
    {
        foreach (var kind in new[] { Seals.Kind.Sealy, Seals.Kind.Secelia, Seals.Kind.Tuf })
        {
            Seals.TestPick = kind;
            yield return Open(9);
            Calm();
            var look = FindFirstObjectByType<SealLook>();
            if (look == null) { Check(false, kind + " has a puppet"); continue; }
            var ik = look.GetComponentInChildren<IKManager2D>();
            var animator = look.GetComponentInChildren<Animator>();
            var skins = look.GetComponentsInChildren<SpriteSkin>();
            Check(ik.solvers.Count == 3 && ik.solvers.All(s => s.isValid && s.allChainsHaveTargets) && skins.Length >= 5 && skins.All(s => s.rootTransform != null),
                kind + " is a puppet: " + skins.Length + " parts, " + ik.solvers.Count + " IK handles");
            var chains = ik.solvers.Select(s => s.GetChain(0)).ToArray();
            float size = look.HeadPicture.bounds.size.x;

            Rect room; PlayArea.TryGet(out room);
            float line; PlayArea.TryWaterTop(out line);
            seal.transform.position = new Vector3(room.center.x, line - 2.4f, seal.transform.position.z);
            seal.ReleaseMoveInput(); yield return 1.2;
            float calm = 0f, busy = 0f, miss = 0f;
            foreach (bool swim in new[] { false, true })
            {
                float low = 999f, high = -999f; double end = Now + 1.4; bool shot = false;
                while (Now < end)
                {
                    if (swim) seal.SetMoveInput(Now < end - 0.7 ? new Vector2(1f, 0f) : new Vector2(-1f, 0f));
                    yield return 0.0;
                    // The turn of the right flipper's first bone against the body.
                    float turn = Mathf.DeltaAngle(0f, chains[1].rootTransform.localEulerAngles.z);
                    if (Now > end - 1.0) { low = Mathf.Min(low, turn); high = Mathf.Max(high, turn); }
                    foreach (var c in chains) miss = Mathf.Max(miss, Vector2.Distance(c.effector.position, c.target.position) / size);
                    if (!shot && Now > end - 0.35) { shot = true; Shot(kind + (swim ? "_swim" : "_rest")); }
                }
                if (swim) busy = high - low; else calm = high - low;
            }
            seal.ReleaseMoveInput();
            Check(busy > calm + 10f && calm > 1f, kind + " flaps when swimming (" + busy.ToString("0") + " degrees) and hardly when resting (" + calm.ToString("0") + ")");
            Check(miss < 0.12f, kind + "'s flippers and tail reach their IK targets (furthest " + miss.ToString("0.00") + " of a head)");
            Check(look.GetComponentsInChildren<SpriteRenderer>().All(r => r.bounds.size.magnitude < size * 6f), "no part is torn away");
            animator.SetTrigger("Hit"); yield return 0.12;
            Shot(kind + "_hit");
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Hit") || animator.GetNextAnimatorStateInfo(0).IsName("Hit"), kind + " plays Hit");
            yield return 0.7;
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Move"), "and goes back to swimming");
        }
        Seals.TestPick = null;
    }
}
