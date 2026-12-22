// © Moein Zavar. All rights reserved.
// Full documentation available at: https://moeinzavar.me/hapthicks

using UnityEditor;
using UnityEngine;

/// <summary>
/// AssetPostprocessor that opens .hapthick files in the custom HapthickEditor when double-clicked in Unity.
/// </summary>

namespace Hapthicks.Editor
{
    public class HapthickAssetPostProcessor : AssetPostprocessor
    {
        /// <summary>
        /// Callback that gets invoked when an asset is opened from the Project window.
        /// This will intercept .hapthick files and open them in the custom editor window.
        /// </summary>
        /// <param name="instanceID">The EntityId of the asset being opened.</param>
        /// <param name="line">Line number (unused, typically 0).</param>
        /// <returns>
        /// True if the asset was handled and default opening should be suppressed, false otherwise.
        /// </returns>
        [UnityEditor.Callbacks.OnOpenAsset(1)]
        public static bool OnOpenAsset(EntityId instanceID, int line)
        {
            // Get the asset path from the EntityId.
            string path = AssetDatabase.GetAssetPath(instanceID);

            // Only handle files that end with .hapthick
            if (!path.EndsWith(".hapthick")) return false;

            // Open the .hapthick file in the custom HapthickEditor
            HapthickEditor.OpenAsset(path);

            // Returning true tells Unity we handled the open event
            return true;
        }
    }
}