using UnityEngine;

/// <summary>
/// Spawns a particle effect at a chosen spawn point while Sealy is swimming underwater.
/// Spawn rate scales with Sealy's swim speed; slow/near-zero speed spawns nothing.
/// </summary>
public class SealWaterParticleSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMovement player;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private GameObject particlePrefab;

    [Tooltip("Optional. Set this to the WaterSurface transform. If left empty, the script falls back to player.exitwaterBodytrigger.")]
    [SerializeField] private Transform waterSurface;

    [Header("Speed -> Spawn Rate")]
    [Tooltip("At or below this swim speed, no particles are spawned.")]
    [SerializeField] private float minSpeed = 0.35f;

    [Tooltip("At this speed or faster, particles spawn at maxSpawnRate.")]
    [SerializeField] private float maxSpeed = 5f;

    [Tooltip("Maximum particle effects spawned per second.")]
    [SerializeField] private float maxSpawnRate = 20f;

    [Tooltip("Sealy must be at least this far below the water surface line.")]
    [SerializeField] private float surfaceMargin = 0.05f;

    [Tooltip("If true, no particles while Sealy is floating with its head out of the water.")]
    [SerializeField] private bool requireNotFloating = true;

    [Header("Particle Lifetime")]
    [Tooltip("Seconds before the spawned particle object is destroyed. Set to 0 to calculate from the ParticleSystem.")]
    [SerializeField] private float destroyAfterSeconds = 2f;

    [Header("Particle Scale")]
    [Tooltip("Multiplier applied on top of the prefab scale. Use 0.1 for small bubbles.")]
    [SerializeField] private Vector3 particleScale = new Vector3(0.1f, 0.1f, 1f);

    [Tooltip("If true, multiply particleScale by the spawnPoint's scale too.")]
    [SerializeField] private bool inheritSpawnPointScale = false;

    private float spawnAccumulator;

    /// <summary>Where the bubbles start: other underwater trails use the same place.</summary>
    public Transform SpawnPoint { get { return spawnPoint; } }

    private void Awake()
    {
        if (player == null)
            player = PlayerMovement.FindMain();

        if (spawnPoint == null)
            spawnPoint = transform;

        if (waterSurface == null && player != null && player.exitwaterBodytrigger != null)
            waterSurface = player.exitwaterBodytrigger.transform;
    }

    private void Update()
    {
        if (player == null)
            player = PlayerMovement.FindMain();

        if (player == null || spawnPoint == null || particlePrefab == null)
            return;

        if (!IsBelowWater())
        {
            spawnAccumulator = 0f;
            return;
        }

        // SwimVelocity is zero while in the air, so this measures water movement only.
        float speed = player.SwimVelocity.magnitude;

        if (speed <= minSpeed)
        {
            spawnAccumulator = 0f;
            return;
        }

        float speed01 = Mathf.InverseLerp(minSpeed, maxSpeed, speed);
        float spawnRate = Mathf.Lerp(0f, maxSpawnRate, speed01);

        spawnAccumulator += spawnRate * Time.deltaTime;

        while (spawnAccumulator >= 1f)
        {
            spawnAccumulator -= 1f;
            SpawnParticle();
        }
    }

    private bool IsBelowWater()
    {
        if (player == null)
            return false;

        if (player.inAir)
            return false;

        if (requireNotFloating && player.Floating)
            return false;

        if (waterSurface == null)
            return false;

        return player.transform.position.y < waterSurface.position.y - surfaceMargin;
    }

    private void SpawnParticle()
    {
        GameObject fx = Instantiate(particlePrefab, spawnPoint.position, spawnPoint.rotation);

        Vector3 finalScale = particleScale;
        if (inheritSpawnPointScale)
            finalScale = Vector3.Scale(finalScale, spawnPoint.lossyScale);

        fx.transform.localScale = finalScale;

        ParticleSystem ps = fx.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            // Safeguard: Shape mode ignores Transform scale.
            var main = ps.main;
            if (main.scalingMode == ParticleSystemScalingMode.Shape)
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            ps.Play(true);
        }

        float lifetime = destroyAfterSeconds;
        if (lifetime <= 0f && ps != null)
        {
            var main = ps.main;
            lifetime = main.duration + main.startLifetime.constantMax;
        }

        Destroy(fx, Mathf.Max(0.01f, lifetime));
    }
}