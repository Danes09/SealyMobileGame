using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Hooks the asset packs into the game: Cartoon FX Remaster particle effects go into the Juice config,
/// and impact sounds from RegularImpactsSFX go into the audio library under new names.
/// Sealy Bounce > Setup > Use asset pack effects. Safe to run again.
/// </summary>
public static class SealyPackSetup
{
    [MenuItem("Sealy Bounce/Setup/Use asset pack effects")]
    public static void Run()
    {
        var config = Resources.Load<JuiceConfig>("SealyJuiceConfig");
        config.fxBallHit = Prefab("CFXR Hit A (Red)");
        config.fxCrateBreak = Prefab("CFXR2 Debris Wood Hit (Unlit, Sphere)");
        config.fxEnemyHit = Prefab("CFXR2 Hit (Contrast)");
        config.fxArmourHit = Prefab("CFXR Impact Glowing HDR (Blue)");
        config.fxEnemyDefeated = Prefab("CFXR2 Enemy Explosion (Unlit)");
        config.fxBomb = Prefab("CFXR2 Explosion (Unlit)");
        config.fxHeal = Prefab("CFXR2 Pickup Heart (+ Stars)");
        config.fxEnergy = Prefab("CFXR2 Magic Stars");
        config.fxPoints = Prefab("CFXR2 Pickup Magic Star");
        config.fxFood = Prefab("CFXR2 Pickup Diamond (+ Stars)");
        config.fxSplash = Prefab("CFXR Water Splash (Smaller)");
        config.fxRipple = Prefab("CFXR Water Ripples");
        config.fxStun = Prefab("CFXR2 Expression Stun (Timed)");
        var sealy = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/New Sealy.prefab");
        if (sealy != null && sealy.GetComponentInChildren<SpriteRenderer>(true) != null) config.sealy = sealy.GetComponentInChildren<SpriteRenderer>(true).sprite;
        EditorUtility.SetDirty(config);

        // Material for the ball trails (a plain sprite shader that takes the trail's colours).
        const string trailPath = "Assets/Resources/SealyTrail.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(trailPath) == null)
            AssetDatabase.CreateAsset(new Material(Shader.Find("Sprites/Default")), trailPath);

        var library = Resources.Load<AudioLibrary>("SealyAudioLibrary");
        SetSound(library, "impact_crate", 0.8f, "SFX_impactdry01", "SFX_impactdry02", "SFX_impactdry03", "SFX_impactdry04");
        SetSound(library, "impact_enemy", 0.7f, "SFX_impactpunchbag01", "SFX_impactpunchbag02", "SFX_impactpunchbag03", "SFX_impactpunchbag04");
        SetSound(library, "impact_armour", 0.6f, "SFX_impactmetal01", "SFX_impactmetal02", "SFX_impactmetal03");
        SetSound(library, "impact_big", 0.8f, "SFX_impactbigheavy01", "SFX_impactbigheavy02", "SFX_impactbigheavy03");
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        Debug.Log("SEALY PACKS: effects and sounds set");
    }

    // Entry point for the command line: -executeMethod SealyPackSetup.RunBatch
    public static void RunBatch()
    {
        Run();
        EditorApplication.Exit(0);
    }

    private static GameObject Prefab(string name)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab \"" + name + "\""))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == name)
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        Debug.LogWarning("SEALY PACKS: no prefab named " + name);
        return null;
    }

    private static void SetSound(AudioLibrary library, string name, float volume, params string[] clipNames)
    {
        var clips = new List<AudioClip>();
        foreach (string clipName in clipNames)
        {
            string guid = AssetDatabase.FindAssets("t:AudioClip " + clipName).FirstOrDefault(g => System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == clipName);
            if (guid != null) clips.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)));
            else Debug.LogWarning("SEALY PACKS: no sound named " + clipName);
        }
        var entry = library.FindSound(name);
        if (entry == null) { entry = new AudioLibrary.Entry { name = name }; library.sounds.Add(entry); }
        entry.clips = clips.ToArray();
        entry.volume = volume;
    }
}
