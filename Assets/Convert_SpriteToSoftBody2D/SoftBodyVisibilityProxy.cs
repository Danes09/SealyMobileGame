// ─────────────────────────────────────────────────────────────────────────────
// SoftBodyVisibilityProxy
// ─────────────────────────────────────────────────────────────────────────────
// Lightweight forwarder that lives on the renderer child GameObject (SoftBody_Mesh
// or SoftBody_SpriteShape). Unity only fires OnBecameVisible / OnBecameInvisible
// on a GameObject that carries a Renderer — the SpriteSoftBody2D root rarely does,
// so this proxy forwards the callbacks back to the owner component.
//
// Lifecycle:
//   Created at runtime by SpriteSoftBody2D.AttachVisibilityProxy().
//   Destroyed at runtime by SpriteSoftBody2D.Cleanup().
//
// IMPORTANT — This class MUST live in its own file named SoftBodyVisibilityProxy.cs.
// Unity maps MonoBehaviour script references by filename; a class defined inside
// another .cs file will show as "Missing Script" in the Inspector and will cause
// prefab-save failures.
// ─────────────────────────────────────────────────────────────────────────────

using UnityEngine;

namespace RoundBoxGames.SpriteSoftBody2D
{
    /// <summary>
    /// Runtime-only visibility forwarder attached to the soft body's renderer child.
    /// Do not add this component manually — it is managed exclusively by
    /// <see cref="SpriteSoftBody2D"/>.
    /// </summary>
    [AddComponentMenu("")]   // hidden from Add Component menu
    public sealed class SoftBodyVisibilityProxy : MonoBehaviour
    {
        /// <summary>The owning soft body component.</summary>
        internal SpriteSoftBody2D Owner;

        private void OnBecameVisible()   => Owner?.OnSoftBodyBecameVisible();
        private void OnBecameInvisible() => Owner?.OnSoftBodyBecameInvisible();
    }
}
