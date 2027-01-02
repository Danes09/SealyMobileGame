using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FallingCrate : SpawnableItem
{
	[SerializeField] private float stunTime = 1.0f;

    [SerializeField] private GameObject bombObject;
    [SerializeField] private GameObject energyObject;
    [SerializeField] private GameObject foodObject;
    [SerializeField] private GameObject healObject;
    [SerializeField] private GameObject pointsObject;

    private Vector2 itemScale = new Vector2(1.0f, 1.0f);
    private int gameEndValue = 0;
    private float bombChance = 1.5f;
    private float energyChance = 3.0f;
    private float foodChance = 4.5f;
    private float healChance = 6.0f;
    private float pointsChance = 7.5f;

	public EventCrateDestroyedByDamage OnCrateDestroyedByDamage;

    private float tempNumber;

    private void Start()
    {
        Destroy(this.gameObject, 5.0f);
        ItemSize.Fit(gameObject, GetComponent<ProjectileScript>() != null ? ItemSize.BossCrate : ItemSize.Crate);   // small: room to dodge on a small screen
        ItemSize.Glow(gameObject, new Color(1f, 0.72f, 0.25f, 0.55f));   // small, but still easy to see coming
        if (growTime > 0f) StartCoroutine(Grow());
    }

    private float growFrom = 1f, growTime;

    /// <summary>It leaves a hand small and is at its full size a moment later.</summary>
    public void GrowFrom(float part, float seconds) { growFrom = part; growTime = seconds; }

    private IEnumerator Grow()
    {
        Vector3 full = transform.localScale;
        for (float t = 0f; t < growTime; t += Time.deltaTime)
        {
            float k = Mathf.Lerp(growFrom, 1f, t / growTime);
            transform.localScale = new Vector3(full.x * k, full.y * k, full.z);
            yield return null;
        }
        transform.localScale = full;
    }

    private void OnCollisionEnter2D(Collision2D collision)
	{
		TakeDamage(collision);
	}

    public void SetStats(Vector2 tItemScale, float tBombChance, float tEnergyChance, float tFoodChance, float tHealChance, float tPointsChance, int tEndValue)
    {
        itemScale = tItemScale;
        gameEndValue = tEndValue;
        bombChance = tBombChance;
        energyChance = tEnergyChance;
        foodChance = tFoodChance;
        healChance = tHealChance;
        pointsChance = tPointsChance;
    }

	// Destroy waits until the end of the frame: without this, a crate that touches two parts of the seal at once hurts twice.
	private bool spent;

	public void TakeDamage(Collision2D collision)
	{
		if (spent) return;
		BouncingBall ball = collision.gameObject.GetComponent<BouncingBall>();
		if (ball)
		{
			spent = true;
			SpawnItem();
			OnCrateDestroyedByDamage?.Invoke();
			return;
		}
	}

	public void DealDamage(Collision2D collision)
	{
		PlayerMovement player = collision.gameObject.GetComponentInParent<PlayerMovement>();

		if (player && !spent && !PlayerManagerScript.Instance.isInvulnerable) //
		{
			spent = true;
			// Tuf catches it, and a tap picks where to throw it.
			if (SealAbilities.Catch(gameObject))
			{
				Destroy(gameObject);
				return;
			}
			// Secelia's quick escape: the crate does nothing, and she picks where to jump.
			if (SealAbilities.Dodge(transform.position))
			{
				Destroy(gameObject);
				return;
			}
			PlayerManagerScript.Instance.TakeDamageFromCrates();
			player.ApplyStun(stunTime);
			var burst = player.GetComponentInChildren<VfxSpawner>();
			if (burst != null) burst.Hit(collision.contactCount > 0 ? (Vector3)collision.GetContact(0).point : transform.position);

			Destroy(gameObject);
			return;
		}
	}

    void SpawnItem()
    {
        if (gameEndValue != 0)
            GameManagerScript.Instance.AddGameEndPoints(gameEndValue);

        GameObject item = null;
        tempNumber = Random.Range(0.0f, 10.0f);

        // While Tuf is hungry most drops are food, so feeding Tuf does not drag on.
        if (TufCharacterScript.AnyHungry() && Random.value < 0.65f)
            tempNumber = Mathf.Lerp(energyChance, foodChance, 0.5f);
        
        if (tempNumber <= bombChance)
        {
            // Spawn Bomb
            item = Instantiate(bombObject, this.transform.position, Quaternion.identity);
        }
        else if (tempNumber <= energyChance && tempNumber > bombChance)
        {
            // Spawn Energy
            item = Instantiate(energyObject, this.transform.position, Quaternion.identity);
        }
        else if (tempNumber <= foodChance && tempNumber > energyChance)
        {
            // Spawn Food
            item = Instantiate(foodObject, this.transform.position, Quaternion.identity);
        }
        else if (tempNumber <= healChance && tempNumber > foodChance)
        {
            // Spawn Heal
            item = Instantiate(healObject, this.transform.position, Quaternion.identity);
        }
        else if (tempNumber <= pointsChance && tempNumber > healChance)
        {
            // Spawn Points
            item = Instantiate(pointsObject, this.transform.position, Quaternion.identity);
        }
        else
        {
            // Spawn Nothing
            Debug.Log("UPDATE: Crate Dropped Nothing");
        }

        if (item != null)
        {
            // Dropped items do not stay forever: bombs vanish sooner, the rest blink out after 10 seconds.
            TimedItem.Add(item, tempNumber <= bombChance ? 3f : 8f);
            // Adjust the size of the item that dropped from the crate.
            item.transform.localScale = new Vector3(item.transform.localScale.x * itemScale.x, item.transform.localScale.y * itemScale.y, 1.0f);
        }

        // Only destroy after spawning item.
        PlayerManagerScript.Instance.GainPointsFromCrates();
        Juice.CrateBroken(transform.position, PlayerManagerScript.Instance.pointsGainedFromCrates);
        var crateSprite = GetComponentInChildren<SpriteRenderer>();
        LevelArt.CrateBreak(crateSprite != null ? crateSprite.bounds.center : transform.position, crateSprite != null ? crateSprite.bounds.size.x * 1.1f : 1f);
        Destroy(this.gameObject);
    }
}

[System.Serializable]
public class EventCrateDestroyedByDamage: UnityEngine.Events.UnityEvent
{

}
