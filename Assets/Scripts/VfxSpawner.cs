using UnityEngine;

/// <summary>
/// The impact burst of a crate breaking or something hitting Sealy. Only the burst: the comic words in these effects
/// (OUCH!, BAM!) appeared on every touch, walls and ball too, and piled up. Numbers (damage, points) say it better.
/// </summary>
public class VfxSpawner : MonoBehaviour
{
	[SerializeField] private GameObject vfxPrefab;

	private const float Size = 0.6f, Rest = 0.25f;     // smaller, and never two in a row at one place
	private float next;

	public void SpawnVfxOnOrigin()
	{
		Spawn(transform.position);
	}

	//! A crate hit Sealy and hurt (called by the crate, which knows for sure).
	public void Hit(Vector3 at) { Spawn(at); }

	//! Something touched Sealy: only thrown things that hurt, and not while the shield is up.
	public void SpawnVfxOnCollisionPoint(Collision2D _collision)
	{
		if (SealAbilities.Covers || (PlayerManagerScript.Instance != null && PlayerManagerScript.Instance.isInvulnerable)) return;
		if (Hurts(_collision)) Spawn(_collision.contactCount > 0 ? (Vector3)_collision.GetContact(0).point : transform.position);
	}

	private static bool Hurts(Collision2D c)
	{
		foreach (var side in new[] { c.collider, c.otherCollider })
			if (side != null && (side.GetComponentInParent<FallingCrate>() != null || side.GetComponentInParent<ProjectileScript>() != null)) return true;
		return false;
	}

	private void Spawn(Vector3 at)
	{
		if (vfxPrefab == null || Time.time < next) return;
		next = Time.time + Rest;
		var fx = Instantiate(vfxPrefab, at, Quaternion.identity);
		var words = fx.transform.Find("Text Random");
		if (words != null) words.gameObject.SetActive(false);
		foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
		{
			var main = ps.main;
			main.scalingMode = ParticleSystemScalingMode.Hierarchy;
		}
		fx.transform.localScale *= Size;
		Destroy(fx, 3f);
	}
}
