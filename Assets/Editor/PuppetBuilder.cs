using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;
using UnityEngine.U2D.IK;

/// <summary>
/// Turns the boned characters in Sprites/P.S.B into puppets that are ready to animate:
///  * every flipper and arm gets a two-bone IK (Limb Solver 2D) with a target to drag,
///  * every tail gets a chain IK (CCD Solver 2D) that bends it towards one target,
///  * a spear or shield without bones follows the hand,
///  * first animations are made: Idle, Swim or Attack, and Hit. They are normal clips, to edit in the Animation window.
/// The puppet stays linked to its .psb, so new art or weights show up by themselves.
/// Menu: Sealy Bounce > Puppets > Make missing puppets. A puppet that exists is never touched, so work done by hand is safe:
/// to have one made again, delete its prefab first.
/// </summary>
public static class PuppetBuilder
{
    private const string Art = "Assets/Sprites/P.S.B/";
    private const string Clips = "Assets/Animation/Puppets/";
    public const string Handles = "IK";

    private class Limb
    {
        public string name, lastBone;       // the bone before it is the upper one
        public Limb(string name, string lastBone) { this.name = name; this.lastBone = lastBone; }
    }

    private class Puppet
    {
        public string file, prefab, back;
        public Limb left, right, extra;     // left and right as seen on the screen
        public string tailFirst, tailLast;
        public string[] tailFins = new string[0], feet = new string[0], hide = new string[0];
        public string head;
        public string[,] holds = new string[0, 0];      // picture, bone that carries it
        public string face, hurtFace;                   // pictures swapped in the Hit animation
        public float tailSwing = 1f;                    // less where the art shows a gap when the tail bends far
        public bool Seal { get { return tailLast != null; } }
        public string Name { get { return Path.GetFileNameWithoutExtension(prefab); } }
    }

    private static readonly Puppet[] All =
    {
        new Puppet { file = "Sealy.psb", prefab = "Assets/Prefabs/Puppets/Sealy Small Puppet.prefab", back = "Spine_1", head = "Head_1",
            left = new Limb("Flipper Left", "Fin_R_Tip"), right = new Limb("Flipper Right", "Fin_L_Tip"),
            tailFirst = "Spine_2", tailLast = "Tail_6", tailFins = new[] { "Tail_Fin_R_1", "Tail_Fin_L_1" } },
        new Puppet { file = "SeciliaSprite.psb", prefab = "Assets/Resources/Seals/SeceliaRig.prefab", back = "Backbone_1", head = "Head",
            left = new Limb("Flipper Left", "Flipper_R_2"), right = new Limb("Flipper Right", "Flipper_L_2"),
            tailFirst = "Backbone_2", tailLast = "Tail_1", tailFins = new[] { "TailFin_R", "TailFin_L" } },
        new Puppet { file = "Tuf.psb", prefab = "Assets/Resources/Seals/TufRig.prefab", back = "Backbone_1", head = "Head_1",
            left = new Limb("Flipper Left", "Flipper_R_2"), right = new Limb("Flipper Right", "Flipper_L2"),
            tailFirst = "Backbone_2", tailLast = "Tail_1", tailFins = new[] { "TailFin_R", "TailFin_L" }, tailSwing = 0.5f },
        new Puppet { file = "Sealy_full_body_with_Shirt.psb", prefab = "Assets/Resources/Seals/SealyRig.prefab", back = "Backbone_1", head = "Head_1",
            left = new Limb("Flipper Left", "Flipper_R_2"), right = new Limb("Flipper Right", "Flipper_L_2"),
            tailFirst = "Backbone_2", tailLast = "TailBone", tailFins = new[] { "TailFin_R", "TailFin_L" } },
        new Puppet { file = "Penguin with spear and shield v2.psb", prefab = "Assets/Prefabs/Puppets/Penguin Spear Shield Puppet.prefab", back = "Back",
            left = new Limb("Arm Left", "Arm_R_2"), right = new Limb("Arm Right", "Arm_L_2"), feet = new[] { "Feet_R_1", "Feet_L_1" },
            holds = new[,] { { "Spear", "Arm_R_2" }, { "Shield", "Arm_L_2" } } },
        new Puppet { file = "Penguin with spear and shield v2 1.psb", prefab = "Assets/Prefabs/Puppets/Penguin Empty Hands Puppet.prefab", back = "BackBone",
            left = new Limb("Arm Left", "Arm_R_2"), right = new Limb("Arm Right", "Arm_L_2"), feet = new[] { "Feet_R_1", "Feet_L_1" } },
        new Puppet { file = "Penguin_Short_Full_Body.psb", prefab = "Assets/Prefabs/Puppets/Penguin Short Puppet.prefab", back = "Back bone",
            left = new Limb("Flipper Left", "Flipper_R_2"), right = new Limb("Flipper Right", "Flipper_L_2"), extra = new Limb("Flipper Side View", "Flipper_L_Side_2"),
            feet = new[] { "Feet_R", "Feet_L" }, face = "Head_Front", hurtFace = "Penguin_Short_Hit",
            // Seen from the front: the side and back pictures are for other views.
            hide = new[] { "Fin_L_SideView", "Foot_L_Side", "Foot_R_Side", "Head_Side_1", "Head_Side_2", "Head_Back", "Penguin_Short_Hit", "Penguin_Short_Hurt copy" } },
    };

    [MenuItem("Sealy Bounce/Puppets/Make missing puppets")]
    public static void MakeMissing()
    {
        int made = 0;
        foreach (var p in All)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(p.prefab) != null) continue;
            Make(p);
            made++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("PUPPETS made " + made + " of " + All.Length);
    }

    // ------------------------------------------------------------------ bones and IK

    private static void Make(Puppet p)
    {
        var art = AssetDatabase.LoadAssetAtPath<GameObject>(Art + p.file);
        if (art == null) { Debug.LogError("PUPPETS: no character in " + p.file); return; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(art);
        go.name = p.Name;
        try
        {
            foreach (var h in p.hide) Find(go, h).GetComponent<SpriteRenderer>().enabled = false;

            var lengths = BoneLengths(go);
            var ik = go.AddComponent<IKManager2D>();
            ik.alwaysUpdate = false;                    // off screen the bones rest
            var handles = new GameObject(Handles).transform;
            handles.SetParent(go.transform, false);

            foreach (var limb in new[] { p.left, p.right, p.extra })
                if (limb != null) AddLimb(ik, handles, Find(go, limb.lastBone), limb.name, lengths);
            if (p.Seal) AddTail(ik, handles, Find(go, p.tailFirst), Find(go, p.tailLast), lengths);

            for (int i = 0; i < p.holds.GetLength(0); i++) Hold(Find(go, p.holds[i, 0]), Find(go, p.holds[i, 1]));

            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = MakeAnimations(p, go);
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            Directory.CreateDirectory(Path.GetDirectoryName(p.prefab));
            PrefabUtility.SaveAsPrefabAsset(go, p.prefab);
            Debug.Log("PUPPETS made " + p.prefab + " with " + ik.solvers.Count + " IK handles");
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    private static Transform Find(GameObject go, string name)
    {
        var t = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
        if (t == null) throw new Exception("PUPPETS: " + go.name + " has no " + name);
        return t;
    }

    // How long each bone was drawn in the Skinning Editor.
    private static Dictionary<Transform, float> BoneLengths(GameObject go)
    {
        var lengths = new Dictionary<Transform, float>();
        foreach (var skin in go.GetComponentsInChildren<SpriteSkin>(true))
        {
            var bones = skin.GetComponent<SpriteRenderer>().sprite.GetBones();
            var ts = skin.boneTransforms;
            for (int i = 0; i < bones.Length && i < ts.Length; i++) if (ts[i] != null) lengths[ts[i]] = bones[i].length;
        }
        return lengths;
    }

    // The end of the last bone: what the IK moves to the target.
    private static Transform Tip(Transform bone, Dictionary<Transform, float> lengths)
    {
        float length;
        if (!lengths.TryGetValue(bone, out length) || length < 0.05f) length = Mathf.Max(0.3f, bone.localPosition.magnitude);
        var tip = new GameObject(bone.name + " Tip").transform;
        tip.SetParent(bone, false);
        tip.localPosition = new Vector3(length, 0f, 0f);
        return tip;
    }

    private static Transform Target(Transform handles, string name, Transform tip)
    {
        var t = new GameObject(name + " Target").transform;
        t.SetParent(handles, false);
        t.SetPositionAndRotation(tip.position, tip.rotation);
        return t;
    }

    private static void AddLimb(IKManager2D ik, Transform handles, Transform lower, string name, Dictionary<Transform, float> lengths)
    {
        var tip = Tip(lower, lengths);
        var solver = new GameObject(name + " IK").AddComponent<LimbSolver2D>();
        solver.transform.SetParent(handles, false);
        var chain = solver.GetChain(0);
        chain.effector = tip;
        chain.target = Target(handles, name, tip);
        solver.constrainRotation = false;
        solver.solveFromDefaultPose = true;
        // Bend the elbow the way it was drawn.
        solver.flip = Mathf.DeltaAngle(0f, lower.localEulerAngles.z) > 0f;
        solver.Initialize();
        ik.AddSolver(solver);
    }

    private static void AddTail(IKManager2D ik, Transform handles, Transform first, Transform last, Dictionary<Transform, float> lengths)
    {
        var tip = Tip(last, lengths);
        var solver = new GameObject("Tail IK").AddComponent<CCDSolver2D>();
        solver.transform.SetParent(handles, false);
        int count = 2;
        for (var t = last; t != first; t = t.parent) count++;
        var chain = solver.GetChain(0);
        chain.effector = tip;
        chain.target = Target(handles, "Tail", tip);
        chain.transformCount = count;
        solver.iterations = 12;
        solver.velocity = 0.35f;                // shares the bend over all the bones
        solver.constrainRotation = false;
        solver.solveFromDefaultPose = true;     // the same target always gives the same tail
        solver.Initialize();
        ik.AddSolver(solver);
    }

    // The .psb keeps its own tree, so a spear is not moved under the hand: it follows it.
    private static void Hold(Transform item, Transform hand)
    {
        var c = item.gameObject.AddComponent<ParentConstraint>();
        c.AddSource(new ConstraintSource { sourceTransform = hand, weight = 1f });
        c.SetTranslationOffset(0, hand.InverseTransformPoint(item.position));
        c.SetRotationOffset(0, (Quaternion.Inverse(hand.rotation) * item.rotation).eulerAngles);
        c.locked = true;
        c.constraintActive = true;
    }

    // ------------------------------------------------------------------ first animations

    private static AnimatorController MakeAnimations(Puppet p, GameObject go)
    {
        string folder = Clips + p.Name.Replace("Rig", "").Replace(" Puppet", "");
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        var controller = AnimatorController.CreateAnimatorControllerAtPath(folder + "/" + Path.GetFileName(folder) + ".controller");
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        var machine = controller.layers[0].stateMachine;

        AnimationClip idle = p.Seal ? SealMove(p, go, 2.4f, 5f, 6f, 5f) : PenguinIdle(p, go);
        Save(idle, folder + "/Idle.anim", true);
        AnimatorState main;
        if (p.Seal)
        {
            // Speed 0 = Idle, 1 = Swim, anything between is a mix.
            var swim = SealMove(p, go, 0.7f, 24f, 20f, 26f);
            Save(swim, folder + "/Swim.anim", true);
            BlendTree tree;
            main = controller.CreateBlendTreeInController("Move", out tree);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(swim, 1f);
        }
        else
        {
            main = machine.AddState("Idle");
            main.motion = idle;
            var act = PenguinAct(p, go);
            string name = p.holds.Length > 0 ? "Attack" : "Wave";
            Save(act, folder + "/" + name + ".anim", false);
            controller.AddParameter(name, AnimatorControllerParameterType.Trigger);
            Once(machine, main, act, name);
        }
        machine.defaultState = main;
        var hit = Hit(p, go);
        Save(hit, folder + "/Hit.anim", false);
        Once(machine, main, hit, "Hit");
        return controller;
    }

    private static void Once(AnimatorStateMachine machine, AnimatorState back, AnimationClip clip, string trigger)
    {
        var state = machine.AddState(trigger);
        state.motion = clip;
        var go = machine.AddAnyStateTransition(state);
        go.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        go.duration = 0.05f; go.hasExitTime = false; go.canTransitionToSelf = true;
        var home = state.AddTransition(back);
        home.hasExitTime = true; home.exitTime = 0.85f; home.duration = 0.12f;
    }

    private static void Save(AnimationClip clip, string path, bool loop)
    {
        var s = AnimationUtility.GetAnimationClipSettings(clip);
        s.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, s);
        AssetDatabase.CreateAsset(clip, path);
    }

    // A clip in the making: keys a value that follows a function of time (0 to 1).
    private class Maker
    {
        public readonly AnimationClip clip = new AnimationClip { frameRate = 60f };
        private readonly GameObject go;
        private readonly float seconds;
        private readonly float[] at;
        public Maker(GameObject go, float seconds, params float[] at)
        {
            this.go = go; this.seconds = seconds;
            this.at = at.Length > 0 ? at : Enumerable.Range(0, 9).Select(i => i / 8f).ToArray();
        }

        private void Curve(Transform t, Type type, string property, Func<float, float> value)
        {
            var c = new AnimationCurve(at.Select(a => new Keyframe(a * seconds, value(a))).ToArray());
            for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
            if (Mathf.Approximately(value(at[0]), value(at[at.Length - 1])) && at.Length == 9)
            {
                // A loop: the same slope at both ends, so no jerk where it starts again.
                var k = c.keys; int n = k.Length - 1;
                float slope = (k[1].value - k[n - 1].value) / (2f * k[1].time);
                k[0].inTangent = k[0].outTangent = k[n].inTangent = k[n].outTangent = slope;
                c.keys = k;
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(t, go.transform), type, property), c);
        }

        public void Turn(Transform t, Func<float, float> degrees)
        {
            float rest = t.localEulerAngles.z;
            Curve(t, typeof(Transform), "localEulerAnglesRaw.x", a => 0f);
            Curve(t, typeof(Transform), "localEulerAnglesRaw.y", a => 0f);
            Curve(t, typeof(Transform), "localEulerAnglesRaw.z", a => rest + degrees(a));
        }

        public void Shift(Transform t, Func<float, Vector2> by)
        {
            Vector3 rest = t.localPosition;
            Curve(t, typeof(Transform), "m_LocalPosition.x", a => rest.x + by(a).x);
            Curve(t, typeof(Transform), "m_LocalPosition.y", a => rest.y + by(a).y);
            Curve(t, typeof(Transform), "m_LocalPosition.z", a => rest.z);
        }

        /// <summary>Swings an IK target around a joint. Reach below 1 pulls it in, which bends the elbow.</summary>
        public void Swing(Transform target, Transform joint, Func<float, float> degrees, Func<float, float> reach = null)
        {
            var parent = target.parent;
            Vector2 home = target.localPosition, middle = parent.InverseTransformPoint(joint.position);
            Shift(target, a => middle + (Vector2)(Quaternion.Euler(0f, 0f, degrees(a)) * (home - middle)) * (reach == null ? 1f : reach(a)) - home);
        }

        public void Show(Transform picture, bool from, bool middle)
        {
            var c = new AnimationCurve(new Keyframe(0f, middle ? 1f : 0f), new Keyframe(seconds * 0.8f, from ? 1f : 0f), new Keyframe(seconds, from ? 1f : 0f));
            for (int i = 0; i < 3; i++) { AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.Constant); AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.Constant); }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(picture, go.transform), typeof(SpriteRenderer), "m_Enabled"), c);
        }
    }

    private static float Wave(float a, float late = 0f) { return Mathf.Sin((a - late) * 2f * Mathf.PI); }

    private static Transform Handle(GameObject go, string name) { return go.transform.Find(Handles + "/" + name + " Target"); }

    // Flippers push out and down, the tail follows a little later and its fins last, like a wave through the body.
    private static AnimationClip SealMove(Puppet p, GameObject go, float seconds, float flap, float open, float tail)
    {
        var m = new Maker(go, seconds);
        tail *= p.tailSwing;
        Transform left = Find(go, p.left.lastBone).parent, right = Find(go, p.right.lastBone).parent;
        m.Swing(Handle(go, p.left.name), left, a => -(open + flap * Wave(a)), a => 0.95f + 0.05f * Wave(a, 0.15f));
        m.Swing(Handle(go, p.right.name), right, a => open + flap * Wave(a), a => 0.95f + 0.05f * Wave(a, 0.15f));
        m.Swing(Handle(go, "Tail"), Find(go, p.tailFirst), a => tail * Wave(a, 0.1f), a => 0.96f);
        foreach (var f in p.tailFins) m.Turn(Find(go, f), a => tail * 0.6f * Wave(a, 0.25f));
        m.Turn(Find(go, p.head), a => -tail * 0.12f * Wave(a));
        return m.clip;
    }

    // Breathing: the body goes up and down on its feet, the arms follow a little later.
    private static AnimationClip PenguinIdle(Puppet p, GameObject go)
    {
        var m = new Maker(go, 1.8f);
        Breathe(m, p, go, a => Wave(a));
        m.Swing(Handle(go, p.left.name), Find(go, p.left.lastBone).parent, a => -4f + 5f * Wave(a, 0.12f), a => 0.96f);
        m.Swing(Handle(go, p.right.name), Find(go, p.right.lastBone).parent, a => 4f - 5f * Wave(a, 0.12f), a => 0.96f);
        return m.clip;
    }

    private static void Breathe(Maker m, Puppet p, GameObject go, Func<float, float> how)
    {
        var back = Find(go, p.back);
        float size = 0.012f * Height(go);
        m.Shift(back, a => new Vector2(0f, size * how(a)));
        // The feet hang on the back bone: move them the other way so they stay on the ground.
        foreach (var f in p.feet) { var foot = Find(go, f); Vector2 down = back.InverseTransformDirection(Vector3.down); m.Shift(foot, a => down * size * how(a)); }
    }

    private static float Height(GameObject go)
    {
        Bounds? all = null;
        foreach (var r in go.GetComponentsInChildren<SpriteRenderer>()) { if (!r.enabled) continue; if (all == null) all = r.bounds; else { var b = all.Value; b.Encapsulate(r.bounds); all = b; } }
        return all == null ? 1f : all.Value.size.y;
    }

    // With a spear: pull back, stab, come back. Without: a big flap of both arms.
    private static AnimationClip PenguinAct(Puppet p, GameObject go)
    {
        var m = new Maker(go, 0.8f, 0f, 0.3f, 0.45f, 0.6f, 1f);
        Func<float, float> wind = a => a == 0.3f ? -1f : a == 0.45f ? 1f : a == 0.6f ? 0.9f : 0f;
        Transform left = Find(go, p.left.lastBone).parent, right = Find(go, p.right.lastBone).parent;
        if (p.holds.Length > 0)
        {
            m.Swing(Handle(go, p.left.name), left, a => 14f * wind(a), a => wind(a) < 0f ? 0.8f : 1f);
            m.Turn(Find(go, p.back), a => 3f * wind(a));
        }
        else
        {
            m.Swing(Handle(go, p.left.name), left, a => -40f * wind(a), a => 0.97f);
            m.Swing(Handle(go, p.right.name), right, a => 40f * wind(a), a => 0.97f);
        }
        return m.clip;
    }

    // Everything flies out for a moment.
    private static AnimationClip Hit(Puppet p, GameObject go)
    {
        var m = new Maker(go, 0.4f, 0f, 0.2f, 0.5f, 0.75f, 1f);
        Func<float, float> kick = a => a == 0.2f ? 1f : a == 0.5f ? -0.35f : a == 0.75f ? 0.12f : 0f;
        m.Swing(Handle(go, p.left.name), Find(go, p.left.lastBone).parent, a => -45f * kick(a), a => 0.97f);
        m.Swing(Handle(go, p.right.name), Find(go, p.right.lastBone).parent, a => 45f * kick(a), a => 0.97f);
        if (p.Seal) m.Swing(Handle(go, "Tail"), Find(go, p.tailFirst), a => 25f * p.tailSwing * kick(a), a => 0.96f);
        if (p.head != null) m.Turn(Find(go, p.head), a => -9f * kick(a));
        if (p.hurtFace != null) { m.Show(Find(go, p.face), true, false); m.Show(Find(go, p.hurtFace), false, true); }
        return m.clip;
    }
}
