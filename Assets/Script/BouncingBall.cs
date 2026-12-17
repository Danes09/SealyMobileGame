using UnityEngine;

public class BouncingBall : MonoBehaviour
{
	[SerializeField] private int maximumBounces;
	[Tooltip("The strength of bounce applied to ball when the seal collides with it.")]
	[SerializeField] private float initialMoveSpeed = 10.0f;

	//when touch with enemy
	[SerializeField] private float initialMoveSpeeds = 0.5f;
	[SerializeField] private float bounceForceScalings = 0.5f;

	[Tooltip(" For every time the ball hits the water surface, the bounce strength would be scaled by this value geometrically until maximum bounces are reached")]
	[SerializeField] private float bounceForceScaling = 0.7f;

	[SerializeField] private Collider2D damageCollider;
	[SerializeField] private Rigidbody2D rb2d;
	public int currentBounceCount;
	private Vector2 travelDir = Vector2.zero;
	private float curSpeed;
	private bool bounceFromWater;

	[Header("Keeping the ball out of the water")]
	[Tooltip("However Sealy hits the ball, it leaves at least this much upward (0 = flat, 1 = straight up). Stops a hit from above driving the ball into the water.")]
	[SerializeField] [Range(0f, 1f)] private float minimumUpwardHit = 0.55f;
	[Tooltip("After a hit Sealy's body passes through the ball for this long, so a falling Sealy cannot squash it onto the water.")]
	[SerializeField] private float sealPassSeconds = 0.25f;
	[Tooltip("A ball that still ends up under the water pops back out at this share of the normal hit strength.")]
	[SerializeField] [Range(0.1f, 1f)] private float rescuePopStrength = 0.6f;

	private Collider2D[] waterSurfaces = new Collider2D[0];
	private Collider2D passBallCollider;
	private Collider2D passSealCollider;
	private float passUntil;

	//! How many times the ball had to be pulled back out of the water. Stays 0 in normal play.
	public int RescueCount { get; private set; }



    [Header("First level")]
    public bool firstlevel;

    public void CollidedWithObstacles(Collision2D collision)
	{
		bounceFromWater = collision.transform.CompareTag("Water")|| collision.transform.CompareTag("Enemy");//add enemy because when the ball on top of enemy, it will count as bounce

		if (bounceFromWater && currentBounceCount >= maximumBounces)
		{
			//Debug.Log("Stop");
			ApplyTravelDir(Vector2.zero);
			rb2d.linearVelocity = Vector2.zero;
			currentBounceCount = 0;
			damageCollider.enabled = false;
			bounceFromWater = false;

			return;
		}

		Bounce(collision.contacts[0].normal);
		Juice.BallBounced(this);

		//! If bounce on water, increment current bounce count
		if (bounceFromWater)
		{
			currentBounceCount++;
		}

		bounceFromWater = false;
	}

	public void CollidedWithSeal(Collision2D collision)
	{
		HitBySeal(collision.transform.position);
		LetSealPass(collision.otherCollider, collision.collider);
	}

	//! Sealy hit the ball. The ball flies away from Sealy, but never downward.
	public void HitBySeal(Vector2 sealPosition)
	{
		currentBounceCount = 0;
		ApplyTravelDir(SealHitDirection(sealPosition), true);
		damageCollider.enabled = true;

		PlayerManagerScript.Instance.BounceBallEnergy();
		Juice.BallHitBySealy(this);
	}

	//! Direction the ball leaves in after a hit. A hit from below is unchanged.
	//! A hit from the side or from above used to push the ball level or down, into the water; now it goes up and to the side it was on.
	private Vector2 SealHitDirection(Vector2 sealPosition)
	{
		Vector2 away = ((Vector2)this.transform.position - sealPosition).normalized;

		if (away.y >= minimumUpwardHit)
			return away;

		//! Sealy is straight above (or exactly on) the ball: pick a side so the ball does not fly up into Sealy
		if (Mathf.Abs(away.x) < 0.05f)
			away.x = Random.value < 0.5f ? -0.6f : 0.6f;

		away.y = minimumUpwardHit;
		return away.normalized;
	}

	//! Sealy is far heavier than the ball. Without this a falling Sealy keeps pressing the ball onto the water after the hit and the ball stops dead.
	private void LetSealPass(Collider2D ballCollider, Collider2D sealCollider)
	{
		if (ballCollider == null || sealCollider == null || sealPassSeconds <= 0f)
			return;

		EndSealPass();
		Physics2D.IgnoreCollision(ballCollider, sealCollider, true);
		passBallCollider = ballCollider;
		passSealCollider = sealCollider;
		passUntil = Time.time + sealPassSeconds;
	}

	private void EndSealPass()
	{
		if (passBallCollider != null && passSealCollider != null)
			Physics2D.IgnoreCollision(passBallCollider, passSealCollider, false);

		passBallCollider = null;
		passSealCollider = null;
	}

	public void CollidedWithDamageable(Collision2D collision)
	{
		Bounce(collision.contacts[0].normal);

		if (collision.gameObject.tag == "Enemy")
		{
			// Damage the enemy if hits enemy. Enemy layer is Damagable.
			collision.gameObject.GetComponent<EnemyManagerScript>().EnemyIsHit(1);

            ApplyTravelDirs((this.transform.position - collision.transform.position).normalized, true);
            damageCollider.enabled = true;

        }
		else if (collision.gameObject.tag == "Object")
		{
			// Collided with any object.
			collision.gameObject.GetComponent<ItemDataScript>().CheckItemData();
        }
        else if (collision.gameObject.tag == "Destructible")
        {
            // Collided with any object.
            if (firstlevel == true)
            {
                GameUIManagerScript.Instance.boxleft -= 1;
            }
        }
    }
	//! Apply force to ball towards the defined direction. 
	//! byScaledVelocity : Should the force applied be based on initialMoveSpeed scaled by number of bounces?
	public void ApplyTravelDir(Vector2 direction, bool byScaledVelocity = false)
	{
		curSpeed = byScaledVelocity ? initialMoveSpeed * (Mathf.Pow(bounceForceScaling, currentBounceCount)) : rb2d.linearVelocity.magnitude;

		//! Force velocity to zero so that the bounce force is consistent
		rb2d.linearVelocity = Vector2.zero;

		rb2d.AddForce(direction * curSpeed, ForceMode2D.Impulse);
	}
	public void ApplyTravelDirs(Vector2 direction, bool byScaledVelocity = false)
	{
		curSpeed = byScaledVelocity ? initialMoveSpeeds * (Mathf.Pow(bounceForceScalings, currentBounceCount)) : rb2d.linearVelocity.magnitude;

		//! Force velocity to zero so that the bounce force is consistent
		rb2d.linearVelocity = Vector2.zero;

		rb2d.AddForce(direction * curSpeed, ForceMode2D.Impulse);
	}

	public void Reset()
	{
		currentBounceCount = maximumBounces;
	}

	private void Bounce(Vector2 normal)
	{
		Vector2 dir = (Vector3.Reflect(travelDir, normal) + Utils.CreateNoiseVector(-15, 15)).normalized;

		//! travelDir is one frame old. If Sealy knocked the ball down in that same frame, the "reflection" points into the water.
		//! A ball that lands on water always leaves upward.
		if (bounceFromWater && normal.y > 0.5f && dir.y < 0.35f)
		{
			dir.y = Mathf.Max(Mathf.Abs(dir.y), 0.35f);
			dir.Normalize();
		}

		dir = TowardMiddle(dir);
		ApplyTravelDir(dir, bounceFromWater);
	}

	//! Near a side wall a bounce always heads back toward the middle, so the ball cannot keep bouncing up and down along one side.
	private Vector2 TowardMiddle(Vector2 dir)
	{
		Rect area;
		if (!PlayArea.TryGet(out area))
			return dir;

		float offset = transform.position.x - area.center.x;
		if (Mathf.Abs(offset) < area.width * 0.2f)
			return dir;

		float inward = -Mathf.Sign(offset);
		if (dir.x * inward >= 0.3f)
			return dir;

		dir.x = inward * 0.45f;
		dir.y = dir.y >= 0f ? Mathf.Max(dir.y, 0.35f) : Mathf.Min(dir.y, -0.35f);
		return dir.normalized;
	}

	private float stillTime;

	//! A ball that comes to rest anywhere but on the water (on a cage, on a platform edge) is knocked down toward the middle.
	private void UnstickIfResting()
	{
		float water;
		bool restingOnWater = PlayArea.TryWaterTop(out water) && rb2d.position.y < water + 0.6f;
		if (restingOnWater || rb2d.linearVelocity.sqrMagnitude > 0.8f * 0.8f || rb2d.bodyType != RigidbodyType2D.Dynamic)
		{
			stillTime = 0f;
			return;
		}

		stillTime += Time.fixedDeltaTime;
		if (stillTime < 0.35f)
			return;

		stillTime = 0f;
		Rect area;
		float centre = PlayArea.TryGet(out area) ? area.center.x : 0f;
		float side = Mathf.Abs(rb2d.position.x - centre) > 0.3f ? -Mathf.Sign(rb2d.position.x - centre) : (Random.value < 0.5f ? -1f : 1f);
		rb2d.linearVelocity = Vector2.zero;
		rb2d.AddForce(new Vector2(side * 0.5f, -1f).normalized * initialMoveSpeed * 0.45f, ForceMode2D.Impulse);
		UnstickCount++;
	}

	public int UnstickCount { get; private set; }

	//! The ball never leaves the walls: put it back inside and send it inward.
	private void KeepInPlayArea()
	{
		if (rb2d.bodyType != RigidbodyType2D.Dynamic)
			return;

		bool moved;
		Vector2 inside = PlayArea.Clamp(rb2d.position, 0.25f, out moved);
		if (!moved)
			return;

		Vector2 v = rb2d.linearVelocity;
		if (!Mathf.Approximately(inside.x, rb2d.position.x)) v.x = Mathf.Sign(inside.x - rb2d.position.x) * Mathf.Abs(v.x);
		if (!Mathf.Approximately(inside.y, rb2d.position.y)) v.y = Mathf.Sign(inside.y - rb2d.position.y) * Mathf.Abs(v.y);
		transform.position = new Vector3(inside.x, inside.y, transform.position.z);
		rb2d.position = inside;
		rb2d.linearVelocity = v;
	}

	private void Start()
	{
		currentBounceCount = maximumBounces;

		var waterObjects = GameObject.FindGameObjectsWithTag("Water");
		var found = new System.Collections.Generic.List<Collider2D>();
		foreach (var waterObject in waterObjects)
		{
			var surface = waterObject.GetComponent<Collider2D>();
			if (surface != null && !surface.isTrigger)
				found.Add(surface);
		}
		waterSurfaces = found.ToArray();

		StopSealShovingBall();
	}

	//! Sealy weighs 10000 times more than the ball and is moved by code, not by physics. When Sealy landed on the ball,
	//! Sealy's body shoved it straight through the thin water surface and it stayed under: the "drowned ball" bug.
	//! The ball still feels the touch (so the hit still happens) but takes no push from Sealy's body.
	private void StopSealShovingBall()
	{
		int ballTouchLayer = LayerMask.NameToLayer("Interactable");
		int sealTouchLayer = LayerMask.NameToLayer("PlayerInteract");
		if (ballTouchLayer < 0 || sealTouchLayer < 0)
			return;

		foreach (var ballCollider in GetComponentsInChildren<Collider2D>(true))
		{
			if (ballCollider.gameObject.layer == ballTouchLayer)
				ballCollider.forceReceiveLayers &= ~(1 << sealTouchLayer);
		}
	}

	private void OnDisable()
	{
		EndSealPass();
	}

	private void FixedUpdate()
	{
		if (passBallCollider != null && Time.time >= passUntil)
			EndSealPass();

		RescueFromWater();
		KeepInPlayArea();
		UnstickIfResting();
	}

	//! Safety net: the ball should never be under the water surface. If anything pushes it there, pop it back out.
	private void RescueFromWater()
	{
		Vector2 pos = rb2d.position;

		foreach (var surface in waterSurfaces)
		{
			if (surface == null || !surface.isActiveAndEnabled)
				continue;

			Bounds bounds = surface.bounds;
			bool overThisWater = pos.x >= bounds.min.x && pos.x <= bounds.max.x;
			bool underSurface = pos.y < bounds.max.y && pos.y > bounds.max.y - 30f;

			if (!overThisWater || !underSurface)
				continue;

			float radius = 0.25f;
			if (damageCollider is CircleCollider2D circle)
				radius = circle.radius * Mathf.Abs(circle.transform.lossyScale.y);

			Vector2 surfacePoint = new Vector2(pos.x, bounds.max.y);
			Vector2 above = surfacePoint + Vector2.up * (radius + 0.02f);
			transform.position = new Vector3(above.x, above.y, transform.position.z);
			rb2d.position = above;
			rb2d.linearVelocity = Vector2.zero;
			currentBounceCount = 0;
			rb2d.AddForce(new Vector2(Random.Range(-0.3f, 0.3f), 1f).normalized * initialMoveSpeed * rescuePopStrength, ForceMode2D.Impulse);

			RescueCount++;
			Juice.WaterEnter(surfacePoint);
			return;
		}
	}

	private void Update()
	{
		travelDir = rb2d.linearVelocity.normalized;
		CheckForZeroVelo();

	}

	void CheckForZeroVelo()
	{
		if (rb2d.IsSleeping())
		{
			//Debug.Log("BALL STOPPED MOVING SO FORCE IT TO MOVE");
			rb2d.AddForce(new Vector2(Random.Range(-20.0f, 20.0f), 0.0f));
		}
	}
}
