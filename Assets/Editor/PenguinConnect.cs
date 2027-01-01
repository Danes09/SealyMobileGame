using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Rendering;
using UnityEngine.U2D.IK;

/// <summary>
/// Puts the boned penguins to work in the two penguin prefabs of the levels:
///  * Enemy: the puppet that is already in it gets its bones connected to PenguinPuppetManager, and holds the crate it throws;
///  * TestEnemy2: gets the Penguin Spear Shield Puppet.
/// The old cut-out pictures are only switched off: their feet still say where the ground is.
/// Menu: Sealy Bounce > Puppets > Connect penguins. A prefab that is connected already is left alone.
/// </summary>
public static class PenguinConnect
{
    private const string Crates = "Assets/Prefabs/Enemy.prefab", Spears = "Assets/Prefabs/TestEnemy2.prefab";
    private const string SpearPuppet = "Assets/Prefabs/Puppets/Penguin Spear Shield Puppet.prefab";

    // Seen from the front: the side and back pictures are for other views.
    private static readonly string[] OtherViews = { "Fin_L_SideView", "Foot_L_Side", "Foot_R_Side", "Head_Side_1", "Head_Side_2", "Head_Back", "Penguin_Short_Hit", "Penguin_Short_Hurt copy" };

    [MenuItem("Sealy Bounce/Puppets/Connect penguins")]
    public static void Connect()
    {
        HoldAtAnySize();
        Change(Crates, CratePenguin);
        Change(Spears, SpearPenguin);
    }

    private static void Change(string path, Action<GameObject> how)
    {
        var go = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (go.GetComponentInChildren<PenguinPuppet>(true) != null) { Debug.Log("PENGUINS " + go.name + " is connected already"); return; }
            how(go);
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Debug.Log("PENGUINS connected " + go.name);
        }
        finally { PrefabUtility.UnloadPrefabContents(go); }
    }

    // The first spear puppet had Parent Constraints, which only fit at the size it was drawn in.
    private static void HoldAtAnySize()
    {
        var go = PrefabUtility.LoadPrefabContents(SpearPuppet);
        try
        {
            var old = go.GetComponentsInChildren<ParentConstraint>(true);
            if (old.Length == 0) return;
            foreach (var c in old)
            {
                var hand = c.GetSource(0).sourceTransform;
                var item = c.gameObject;
                UnityEngine.Object.DestroyImmediate(c);
                item.AddComponent<PuppetHold>().Take(hand);
            }
            PrefabUtility.SaveAsPrefabAsset(go, SpearPuppet);
            Debug.Log("PENGUINS the spear puppet holds " + old.Length + " things at any size");
        }
        finally { PrefabUtility.UnloadPrefabContents(go); }
    }

    private static Transform Find(Transform root, string name)
    {
        var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
        if (t == null) throw new Exception("PENGUINS: " + root.name + " has no " + name);
        return t;
    }

    // The old pictures go, their Animator too. Returns the material they had.
    private static Material HideOld(Transform old, out int order)
    {
        var head = Find(old, "Penguin_Short_Head").GetComponent<SpriteRenderer>();
        order = head.sortingOrder;
        foreach (var r in old.GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = false;
        old.GetComponent<Animator>().enabled = false;
        return head.sharedMaterial;
    }

    private static void Group(GameObject go, int order, Material material)
    {
        go.AddComponent<SortingGroup>().sortingOrder = order;
        foreach (var r in go.GetComponentsInChildren<SpriteRenderer>(true)) r.sharedMaterial = material;
    }

    private static void CratePenguin(GameObject go)
    {
        var old = go.transform.Find("Penguin");
        var crate = Find(old, "Crate").GetComponent<SpriteRenderer>();
        int order;
        var material = HideOld(old, out order);

        var m = go.GetComponentInChildren<PenguinPuppetManager>(true);
        var puppet = m.transform.Find("Penguin_Short_Full_Body");
        foreach (var v in OtherViews) Find(puppet, v).GetComponent<SpriteRenderer>().enabled = false;
        puppet.GetComponent<IKManager2D>().alwaysUpdate = false;        // off screen the bones rest

        // The crate in its hand, the same picture as the one that flies.
        var hand = Find(puppet, "F_R_Target");
        var held = new GameObject("Held Crate").AddComponent<SpriteRenderer>();
        held.sprite = crate.sprite;
        held.sortingOrder = 20;
        held.transform.SetParent(hand, false);
        held.transform.rotation = Quaternion.Euler(0f, 0f, 8f);
        held.transform.position = hand.position + new Vector3(-0.05f, -0.07f, 0f);
        float size = 0.4f / crate.sprite.bounds.size.y;
        var s = hand.lossyScale;
        held.transform.localScale = new Vector3(size / s.x, size / s.y, 1f);
        Group(m.gameObject, order, material);

        var spawner = old.GetComponent<ObjectSpawner>();
        spawner.puppet = m;
        var so = new SerializedObject(spawner);
        so.FindProperty("spawnPosition").objectReferenceValue = held.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        m.throwAnchor = m.transform;
        m.bodyRoot = Find(puppet, "Back bone");
        m.leftWing = Find(puppet, "Flipper_R_1");                       // the arm that throws
        m.rightWing = Find(puppet, "Flipper_L_1");
        m.leftLeg = Find(puppet, "Feet_R");
        m.rightLeg = Find(puppet, "Feet_L");
        m.squashRoot = puppet;
        m.crateSpawner = spawner;
        m.autoTriggerCrateSpawnerOnRelease = true;
        m.heldCrateVisual = held.transform;
        m.windupBodyLean = -4f; m.releaseBodyLean = 5f;                 // its feet hang on the same bone: more lifts one off the ground
        m.hitRecoilAngle = 9f;
        m.defaultWindupDuration = 0.6f;                                 // long enough to see it coming

        var p = m.gameObject.AddComponent<PenguinPuppet>();
        p.manager = m;
        p.crates = spawner;
        p.oldPicture = old.gameObject;
        p.face = Find(puppet, "Head_Front").GetComponent<SpriteRenderer>();
        p.hurtFace = Find(puppet, "Penguin_Short_Hit").GetComponent<SpriteRenderer>();
    }

    private static void SpearPenguin(GameObject go)
    {
        var old = go.transform.Find("Penguin");
        int order;
        var material = HideOld(old, out order);

        var holder = new GameObject("Puppet").transform;
        holder.SetParent(go.transform, false);
        var puppet = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SpearPuppet), holder)).transform;
        // As tall as the old one, feet on the same line, and the spear on the same side.
        const float size = 0.088f, soles = 1.9f;
        puppet.localScale = new Vector3(-size, size, size);
        puppet.localPosition = new Vector3(0f, -0.38f - soles * size, 0f);
        Group(holder.gameObject, order, material);

        var p = holder.gameObject.AddComponent<PenguinPuppet>();
        p.animator = puppet.GetComponent<Animator>();
        p.oldPicture = old.gameObject;
        foreach (var s in go.GetComponentsInChildren<ObjectSpawner>(true)) s.thrower = p;
    }
}
