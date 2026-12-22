// © Moein Zavar. All rights reserved.
// Full documentation available at: https://moeinzavar.me/hapthicks

using UnityEditor;
using UnityEngine;

namespace Hapthicks.Editor
{
    public class HapthickImporter : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (string path in imported)
            {
                if (path.EndsWith(".hapthick"))
                {
                    // Try to load it as a TextAsset
                    TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                    if (asset != null)
                    {
                        Debug.Log($"[HapthickImporter] Successfully imported as TextAsset: {path}");
                    }
                }
            }
        }
    }
}