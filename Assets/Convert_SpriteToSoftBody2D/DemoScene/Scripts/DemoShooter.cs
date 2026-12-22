using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    /// <summary>
    /// Simple demo shooter. Instantiates a projectile prefab from a fire point, aims
    /// toward the mouse cursor, and optionally applies a blowback impulse to the
    /// attached Rigidbody / Rigidbody2D.
    /// </summary>
    public class DemoShooter : MonoBehaviour
    {
        public enum MovementMode { _2D, _3D }

        // ── General ──────────────────────────────────────────────────────────────

        [Header("Mode")]
        public MovementMode movementMode = MovementMode._2D;

        // ── Projectile ────────────────────────────────────────────────────────────

        [Header("Projectile")]
        [Tooltip("Prefab to instantiate when firing. Must have a Rigidbody2D (2D) or Rigidbody (3D).")]
        public GameObject projectilePrefab;

        [Tooltip("Spawn point for the projectile. Defaults to this transform if left empty.")]
        public Transform firePoint;

        [Tooltip("Speed applied to the projectile's Rigidbody.")]
        public float projectileSpeed = 20f;

        [Tooltip("Seconds before the projectile is automatically destroyed.")]
        public float projectileLifetime = 5f;

        // ── Firing ────────────────────────────────────────────────────────────────

        [Header("Firing")]
        [Tooltip("Minimum seconds between shots.")]
        public float fireRate = 0.3f;

        [Tooltip("When enabled, holding the fire button fires continuously.")]
        public bool automaticFire = false;

        // ── Gun Rotation ──────────────────────────────────────────────────────────

        [Header("Gun Rotation")]
        [Tooltip("When enabled, rotates the gun pivot to face the mouse cursor each frame.")]
        public bool rotateGunToMouse = false;

        [Tooltip("The transform to rotate toward the mouse (e.g. a weapon or arm pivot).")]
        public Transform gunPivot;

        public float offset = 0f;

        [Tooltip("Camera used for mouse-to-world projection. Defaults to Camera.main.")]
        public Camera aimCamera;

        // ── Blowback / Recoil ─────────────────────────────────────────────────────

        [Header("Blowback")]
        [Tooltip("Apply an impulse opposite to the fire direction when shooting.")]
        public bool applyBlowback = false;

        [Tooltip("Strength of the blowback impulse.")]
        public float blowbackForce = 5f;

        [Tooltip("Optional delay in seconds before blowback is applied (0 = instant).")]
        public float blowbackDelay = 0f;

        [Tooltip("Rigidbody2D to apply blowback to (2D mode). Drag the player root here.")]
        public Rigidbody2D blowbackTarget2D;

        [Tooltip("Rigidbody to apply blowback to (3D mode). Drag the player root here.")]
        public Rigidbody blowbackTarget3D;

        // ── Audio ─────────────────────────────────────────────────────────────────

        [Header("Audio")]
        public AudioSource audioSource;
        public AudioClip fireSound;

        // ── Muzzle Flash ──────────────────────────────────────────────────────────

        [Header("Muzzle Flash")]
        [Tooltip("Optional particle system played at the fire point each shot.")]
        public ParticleSystem muzzleFlash;

        [Tooltip("How long the muzzle flash plays before being stopped (0 = let the system control it).")]
        public float muzzleFlashDuration = 0.1f;

        // ── Private ───────────────────────────────────────────────────────────────

        private float lastFireTime = float.NegativeInfinity;
        private Quaternion originalGunRotation;

        private const float MinFireRate = 0.05f;

        // ─────────────────────────────────────────────────────────────────────────

        private void Start()
        {
            if (firePoint == null)
                firePoint = transform;

            if (aimCamera == null)
                aimCamera = Camera.main;

            if (gunPivot != null)
                originalGunRotation = gunPivot.localRotation;
        }

        private void Update()
        {
            if (rotateGunToMouse)
                RotateGunTowardsMouse();

            bool shouldFire = automaticFire
                ? Mouse.current != null && Mouse.current.leftButton.isPressed
                : Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

            if (shouldFire && Time.time - lastFireTime >= Mathf.Max(fireRate, MinFireRate))
                Fire();
        }

        /// <summary>Spawns a projectile aimed at the mouse cursor and optionally applies blowback.</summary>
        private void Fire()
        {
            if (projectilePrefab == null)
            {
                Debug.LogWarning("DemoShooter: No projectile prefab assigned.", this);
                return;
            }

            lastFireTime = Time.time;

            Vector3 fireDir = GetFireDirection();
            Quaternion fireRotation = movementMode == MovementMode._2D
                ? Quaternion.Euler(0f, 0f, Mathf.Atan2(fireDir.y, fireDir.x) * Mathf.Rad2Deg)
                : Quaternion.LookRotation(fireDir);

            GameObject projectile = Instantiate(projectilePrefab, firePoint.position, fireRotation);
            ApplyProjectileVelocity(projectile, fireDir);
            Destroy(projectile, projectileLifetime);

            PlayMuzzleFlash();
            PlayFireSound();

            if (applyBlowback)
            {
                if (blowbackDelay > 0f)
                    StartCoroutine(BlowbackAfterDelay(fireDir));
                else
                    ApplyBlowback(fireDir);
            }
        }

        /// <summary>
        /// Rotates the gun pivot to face the mouse cursor each frame.
        /// Uses the gun pivot's world-space depth for correct perspective camera projection.
        /// Local angle is mirrored when the parent has a negative X scale (player flip).
        /// </summary>
        private void RotateGunTowardsMouse()
        {
            if (gunPivot == null || aimCamera == null || Mouse.current == null)
                return;

            Vector2 mouseScreen = Mouse.current.position.ReadValue();
            float depth = Vector3.Dot(gunPivot.position - aimCamera.transform.position, aimCamera.transform.forward);
            Vector3 mouseWorld = aimCamera.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, depth));

            if (movementMode == MovementMode._2D)
            {
                Vector2 dir = ((Vector2)(mouseWorld - gunPivot.position)).normalized;
                float worldAngle = (Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

                // When the parent is flipped via negative X scale, the local axes are
                // mirrored, so we reflect the angle to keep the gun pointing at the mouse.
                float localAngle = gunPivot.lossyScale.x >= 0f ? worldAngle : 180f - worldAngle ;
                gunPivot.localRotation = Quaternion.Euler(0f, 0f, localAngle + offset);
            }
            else
            {
                Vector3 dir = (mouseWorld - gunPivot.position).normalized;
                if (dir.sqrMagnitude > 0.001f)
                    gunPivot.rotation = Quaternion.LookRotation(dir);
            }
        }

        /// <summary>Returns the fire direction based on the firePoint's orientation, accounting for scale-based flipping.</summary>
        private Vector3 GetFireDirection()
        {
            if (movementMode == MovementMode._2D)
            {
                // transform.right is rotation-only and ignores scale, so we must
                // check lossyScale.x to detect a negative-scale flip and mirror manually.
                float flipSign = firePoint.lossyScale.x >= 0f ? 1f : -1f;
                return ((Vector2)(firePoint.right * flipSign)).normalized;
            }

            return firePoint.forward;
        }

        /// <summary>Applies velocity to the projectile's Rigidbody or Rigidbody2D.</summary>
        private void ApplyProjectileVelocity(GameObject projectile, Vector3 fireDir)
        {
            if (movementMode == MovementMode._2D)
            {
                Rigidbody2D projRb = projectile.GetComponent<Rigidbody2D>();
                if (projRb != null)
                    projRb.linearVelocity = (Vector2)fireDir * projectileSpeed;
            }
            else
            {
                Rigidbody projRb = projectile.GetComponent<Rigidbody>();
                if (projRb != null)
                    projRb.linearVelocity = fireDir * projectileSpeed;
            }
        }

        /// <summary>Applies an impulse opposite to the fire direction.</summary>
        private void ApplyBlowback(Vector3 fireDir)
        {
            Vector3 blowbackDir = -fireDir;

            if (movementMode == MovementMode._2D && blowbackTarget2D != null)
            {
                // Route through DemoPlayerController if present so the blowback
                // is not immediately overridden by the direct linearVelocity set in HandleMovement.
                var playerController = blowbackTarget2D.GetComponent<DemoPlayerController>();
                if (playerController != null)
                    playerController.AddExternalVelocity((Vector2)blowbackDir * blowbackForce);
                else
                    blowbackTarget2D.AddForce((Vector2)blowbackDir * blowbackForce, ForceMode2D.Impulse);
            }
            else if (movementMode == MovementMode._3D && blowbackTarget3D != null)
                blowbackTarget3D.AddForce(blowbackDir * blowbackForce, ForceMode.Impulse);
        }

        private IEnumerator BlowbackAfterDelay(Vector3 fireDir)
        {
            yield return new WaitForSeconds(blowbackDelay);
            ApplyBlowback(fireDir);
        }

        private void PlayMuzzleFlash()
        {
            if (muzzleFlash == null)
                return;

            muzzleFlash.Play();

            if (muzzleFlashDuration > 0f)
                StartCoroutine(StopMuzzleFlash(muzzleFlashDuration));
        }

        private IEnumerator StopMuzzleFlash(float duration)
        {
            yield return new WaitForSeconds(duration);
            if (muzzleFlash != null)
                muzzleFlash.Stop();
        }

        private void PlayFireSound()
        {
            if (audioSource != null && fireSound != null)
                audioSource.PlayOneShot(fireSound);
        }
    }
}
