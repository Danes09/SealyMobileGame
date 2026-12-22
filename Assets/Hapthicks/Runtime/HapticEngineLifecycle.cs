// © Moein Zavar. All rights reserved.
// Full documentation available at: https://moeinzavar.me/hapthicks

using UnityEngine;
using System.Runtime.InteropServices;

namespace Hapthicks
{
    // ============================================================================
    // HapticEngineLifecycle - Manages haptic engine on app lifecycle events
    // ============================================================================
    // Safely refreshes the haptic engine when app returns from background.
    // This clears invalidated players and ensures the engine is ready.
    // ============================================================================

#if UNITY_IOS && !UNITY_EDITOR
    public class HapticEngineLifecycle : MonoBehaviour
    {
        // Safe refresh function that clears invalidated players
        [DllImport("__Internal")]
        private static extern void RefreshHapticEngine();

        // Called when application is paused or resumed
        private void OnApplicationPause(bool pauseStatus)
        {
            if (!pauseStatus)
            {
                // App resumed - refresh engine to clear invalidated players
                RefreshHapticEngine();
            }
        }
        
        // Called when application gains focus
        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus)
            {
                // App gained focus - refresh engine
                RefreshHapticEngine();
            }
        }
    }
#endif
}