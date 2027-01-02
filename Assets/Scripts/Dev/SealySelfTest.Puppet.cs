using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.U2D.Animation;
using UnityEngine.U2D.IK;
using UnityEngine.SceneManagement;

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
        yield return PenguinPuppets();
    }

    private static readonly string[] OldParts = { "Penguin_Short_Head", "Penguin_Short_LeftLeg", "Penguin_Short_RightLeg", "Penguin_Short_LeftWing", "Penguin_Short_RightWing" };

    // From the hand to the nearest point of what it holds.
    private static float FromHand(PuppetHold h)
    {
        var sprite = h.GetComponent<SpriteRenderer>().sprite; Vector2 hand = h.transform.InverseTransformPoint(h.hand.position);
        return sprite.vertices.Min(v => Vector2.Distance(h.transform.TransformPoint(v), h.transform.TransformPoint(hand)));
    }

    private static IEnumerator PenguinPuppets()
    {
        int seen = 0, twice = 0, unseen = 0, other = 0, copies = 0, carried = 0; float farthest = 0f; float offGround = 0f; string where = "";
        PenguinPuppet thrower = null, guard = null;
        foreach (int level in new[] { 9, 14, 20, 33, 45 })
        {
            yield return Open(level);
            yield return 0.6;
            other += All<SealPuppetManager>().Length;
            // The ball prediction works with a copy of Sealy that nobody should see.
            copies += All<SpriteRenderer>().Count(r => r.enabled && r.gameObject.scene != SceneManager.GetActiveScene() && r.GetComponent<SpriteSkin>() != null);
            foreach (var h in All<PuppetHold>()) { carried++; farthest = Mathf.Max(farthest, FromHand(h)); }
            foreach (var e in All<EnemyManagerScript>().Where(x => !x.IsBoss))
            {
                seen++;
                var on = e.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && r.sprite != null).ToArray();
                var p = e.GetComponentInChildren<PenguinPuppet>();
                if (on.Any(r => OldParts.Contains(r.name))) { twice++; where += " " + level + ":" + e.name; }
                if (p == null) { if (!on.Any(r => r.name == "EnemySprite")) { unseen++; where += " " + level + ":" + e.name + " unseen"; } continue; }
                var feet = on.Where(r => r.name == "Foot_R_Front" || r.name == "Foot_L_Front").ToArray();
                if (feet.Length > 0) offGround = Mathf.Max(offGround, Mathf.Abs(feet.Min(r => r.bounds.min.y) - EnemySize.Feet(e.transform)));
            }
            Shot("penguins_level" + level);
        }
        Check(seen > 8 && twice == 0 && unseen == 0, "every penguin is drawn once (" + seen + " looked at, " + twice + " twice, " + unseen + " not at all" + where + ")");
        Check(offGround < 0.06f, "their feet are on the ground (" + offGround.ToString("0.00") + " off)");
        Check(other == 0 && copies == 0, "only one Sealy is drawn (" + copies + " parts of a copy)");
        Check(carried >= 4 && farthest < 0.2f, "spears and shields are in their hands (" + carried + " looked at, furthest " + farthest.ToString("0.00") + ")");
        float start = Time.realtimeSinceStartup; int frames = Time.frameCount; yield return 2.0;
        Note("level 45 with " + All<PenguinPuppet>().Length + " penguin puppets: " + ((Time.frameCount - frames) / (Time.realtimeSinceStartup - start)).ToString("0") + " frames per second");

        foreach (int level in new[] { 9, 14, 20, 33 })
        {
            yield return Open(level);
            yield return 0.5;
            var all = All<PenguinPuppet>();
            thrower = all.FirstOrDefault(p => p.manager != null && p.crates != null && p.GetComponentInParent<EnemyManagerScript>() != null);
            guard = all.FirstOrDefault(p => p.animator != null);
            if (thrower != null && guard != null) break;
        }
        Check(thrower != null && guard != null, "a level has both kinds");
        if (thrower == null || guard == null) yield break;

        // No ball: it would beat them in the middle of a check.
        theBall.gameObject.SetActive(false);
        foreach (var p in new[] { thrower, guard }) p.GetComponentInParent<EnemyManagerScript>().enemyHealth = 50f;
        yield return 0.5;

        // The throw: arm up, and the crate leaves the hand.
        var m = thrower.manager; var hand = m.heldCrateVisual;
        float rest = m.leftWing.localEulerAngles.z, up = 0f;
        int before = All<FallingCrate>().Length; bool held = hand.gameObject.activeInHierarchy;
        m.PlayWindupAndRelease(0.6f);
        bool shot = false; double end = Now + 2; Vector2 from = Vector2.zero; float apart = 99f; bool empty = false;
        while (Now < end && All<FallingCrate>().Length == before)
        {
            up = Mathf.Max(up, Mathf.Abs(Mathf.DeltaAngle(rest, m.leftWing.localEulerAngles.z)));
            from = hand.position;
            if (!shot && up > 60f) { shot = true; Shot("penguin_windup"); }
            yield return 0.0;
        }
        var flying = All<FallingCrate>().FirstOrDefault();
        if (flying != null) { apart = Vector2.Distance(flying.transform.position, from); empty = !hand.gameObject.activeSelf; Shot("penguin_throw"); }
        Check(held && up > 60f, "a crate penguin holds a crate and swings its arm up (" + up.ToString("0") + " degrees)");
        Check(apart < 0.5f && empty, "the crate flies from its hand (" + apart.ToString("0.00") + " away), which is empty then");
        yield return 0.8;
        Check(hand.gameObject.activeSelf && Mathf.Abs(Mathf.DeltaAngle(rest, m.leftWing.localEulerAngles.z)) < 12f, "and it takes the next crate");
        Calm();

        // A copy made in the middle of a throw stands normally (waves and crowds are copies).
        m.PlayWindup(0.3f); yield return 0.6;
        var copy = Instantiate(thrower.GetComponentInParent<EnemyManagerScript>().gameObject);
        yield return 0.6;
        var copied = copy.GetComponentInChildren<PenguinPuppetManager>();
        Check(Mathf.Abs(Mathf.DeltaAngle(rest, copied.leftWing.localEulerAngles.z)) < 12f, "a copy of a throwing penguin stands normally");
        Destroy(copy); m.SnapToRest();

        guard.Jab(); yield return 0.3;
        Shot("penguin_jab");
        float jabbing = guard.GetComponentsInChildren<PuppetHold>().Max(h => FromHand(h));
        Check(jabbing < 0.2f, "the spear stays in the hand while it jabs (" + jabbing.ToString("0.00") + ")");
        Check(guard.animator.GetCurrentAnimatorStateInfo(0).IsName("Attack"), "a spear penguin jabs");
        yield return 1.0;

        // Hit, and beaten.
        foreach (var p in new[] { thrower, guard })
        {
            var e = p.GetComponentInParent<EnemyManagerScript>();
            string kind = p == thrower ? "crate" : "spear";
            e.enemyHealth = 50f; e.enemyArmorHP = 0f;
            float lean = p == thrower ? m.bodyRoot.localEulerAngles.z : 0f, most = 0f; bool hurt = false;
            e.EnemyIsHit(1f);
            end = Now + 0.3;
            while (Now < end)
            {
                yield return 0.0;
                hurt |= p.Hurt && (p.hurtFace == null || p.hurtFace.enabled && !p.face.enabled) && (p.animator == null || p.animator.GetCurrentAnimatorStateInfo(0).IsName("Hit") || p.animator.GetNextAnimatorStateInfo(0).IsName("Hit"));
                if (p == thrower) most = Mathf.Max(most, Mathf.Abs(Mathf.DeltaAngle(lean, m.bodyRoot.localEulerAngles.z)));
            }
            Shot("penguin_hurt_" + kind);
            yield return 0.6;
            Check(hurt && !p.Hurt && (p.hurtFace == null || p.face.enabled && !p.hurtFace.enabled) && (p != thrower || most > 2f), "a " + kind + " penguin flinches and is fine again");
            e.respawnThisEnemy = false;
            e.EnemyIsHit(999f); yield return 0.35;
            bool falling = e != null && e.GetComponentInParent<EnemyFall>() != null && (p.hurtFace == null || p.hurtFace.enabled);
            Shot("penguin_beaten_" + kind);
            yield return 2.0;
            Check(falling && e == null, "beaten, the " + kind + " penguin falls and is gone");
        }
    }
}
