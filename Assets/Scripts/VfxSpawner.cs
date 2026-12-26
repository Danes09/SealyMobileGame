using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VfxSpawner : MonoBehaviour
{
	[SerializeField] private GameObject vfxPrefab;

	public void SpawnVfxOnOrigin()
	{
		Instantiate(vfxPrefab, this.transform.position, Quaternion.identity);
	}

	//! The "OUCH!" when something hits Sealy. Not while the shield is up: nothing hurts then.
	public void SpawnVfxOnCollisionPoint(Collision2D _collision)
	{
		if (PlayerManagerScript.Instance != null && PlayerManagerScript.Instance.isInvulnerable) return;
		Instantiate(vfxPrefab, _collision.GetContact(0).point, Quaternion.identity);
	}
}
