using UnityEngine;

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    /// <summary>
    /// Implement on any character that can ride a moving platform.
    /// The platform calls <see cref="SetPlatformVelocity"/> each physics step while the
    /// passenger is in contact, and passes <see cref="Vector2.zero"/> when contact ends
    /// or the platform stops. The passenger incorporates this velocity into its own movement.
    /// </summary>
    public interface IPlatformPassenger
    {
        /// <summary>
        /// Receives the platform's world-space velocity in metres per second.
        /// </summary>
        void SetPlatformVelocity(Vector2 velocity);
    }
}
