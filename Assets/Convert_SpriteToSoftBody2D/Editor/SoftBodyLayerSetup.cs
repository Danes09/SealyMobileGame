using System;
using UnityEditor;
using UnityEngine;

namespace RoundBoxGames.SpriteSoftBody2D.EditorTools
{
    /// <summary>
    /// Runs once when the asset is first imported into any project.
    /// Ensures a layer named "SoftBody" exists, creating it in the first
    /// available slot if it does not. The layer is required for the soft
    /// body physics points to collide (or not collide) correctly.
    /// </summary>
    [InitializeOnLoad]
    internal static class SoftBodyLayerSetup
    {
        private const string LayerName       = "SoftBody";
        private const string PrefsKey        = "SpriteSoftBody2D_LayerCreated_v1";
        private const int    FirstUserLayer  = 8;   // layers 0-7 are reserved by Unity
        private const int    LastUserLayer   = 31;

        static SoftBodyLayerSetup()
        {
            // Run only once per project — skip on every subsequent domain reload.
            if (SessionState.GetBool(PrefsKey, false)) return;
            SessionState.SetBool(PrefsKey, true);

            // Delay so the AssetDatabase is fully initialised before we write.
            EditorApplication.delayCall += EnsureSoftBodyLayerExists;
        }

        private static void EnsureSoftBodyLayerExists()
        {
            // Check whether the layer already exists under any slot.
            for (int i = 0; i <= LastUserLayer; i++)
            {
                if (LayerMask.LayerToName(i) == LayerName)
                    return; // Already present — nothing to do.
            }

            // Find the first empty user layer slot.
            SerializedObject  tagManager = new SerializedObject(
                AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

            SerializedProperty layers = tagManager.FindProperty("layers");

            int targetIndex = -1;
            for (int i = FirstUserLayer; i <= LastUserLayer; i++)
            {
                SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(slot.stringValue))
                {
                    targetIndex = i;
                    break;
                }
            }

            if (targetIndex == -1)
            {
                Debug.LogWarning(
                    "[SpriteSoftBody2D] Could not create the \"SoftBody\" layer — all 24 user " +
                    "layer slots are occupied. Please free up a layer slot and assign it the " +
                    "name \"SoftBody\", then re-open the project or re-import the asset.");
                return;
            }

            // Write the layer name into the found slot.
            layers.GetArrayElementAtIndex(targetIndex).stringValue = LayerName;
            tagManager.ApplyModifiedProperties();

            Debug.Log(
                $"[SpriteSoftBody2D] Created layer \"{LayerName}\" at index {targetIndex}. " +
                "You can assign this layer to soft body Point Layer fields in the Inspector.");
        }
    }
}
