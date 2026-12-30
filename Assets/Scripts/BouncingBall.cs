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

	[Header("Aiming")]
	[Tooltip("How much Sealy's own swim direction steers a hit (0 = only where Sealy touches the ball, 1 = only where Sealy swims).")]
	[SerializeField] [Range(0f, 1f)] private float swimAim = 0.55f;
	[Tooltip("Speed the ball keeps after hitting an enemy, as a share of a Sealy hit.")]
	[SerializeField] [Range(0f, 1f)] private float enemyRebound = 0.55f;

	// The ball's speed at the end of the last physics step: what it hit things with.
	private Vector2 lastVelocity;

	public float HitSpeed { get { return initialMoveSpeed; } }
	//! What the ball hit something with, before the bounce changed it.
	public Vector2 HitWith { get { return lastVelocity; } }
	public float Gravity { get { return Physics2D.gravity.y * rb2d.gravityScale; } }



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

	//! Every ball in play, for scripts that look for the nearest one.
	public static readonly System.Collections.Generic.List<BouncingBall> All = new System.Collections.Generic.List<BouncingBall>();
	public Vector2 Velocity { get { return rb2d.linearVelocity; } }
	public bool IsLoose { get { return rb2d.bodyType == RigidbodyType2D.Dynamic && rb2d.simulated; } }

	private const float KickPassSeconds = 0.3f;
	private float kickPassUntil;
	private readonly System.Collections.Generic.List<Collider2D> kickPassBall = new System.Collections.Generic.List<Collider2D>();
	private readonly System.Collections.Generic.List<Collider2D> kickPassSeal = new System.Collections.Generic.List<Collider2D>();

	//! An aimed strike (KickAim): the ball leaves with exactly this speed and direction. It passes through Sealy for a
	//! moment, so Sealy's own body is never in the way of the shot.
	public void Kick(Vector2 velocity, PlayerMovement sealy)
	{
		EndEnemyPass();
		currentBounceCount = 0;
		damageCollider.enabled = true;
		rb2d.linearVelocity = velocity;
		lastVelocity = velocity;
		travelDir = velocity.normalized;

		EndKickPass();
		kickPassUntil = Time.time + KickPassSeconds;
		kickPassBall.AddRange(GetComponentsInChildren<Collider2D>());
		kickPassSeal.AddRange(sealy.GetComponentsInChildren<Collider2D>());
		SetKickPass(true);

		PlayerManagerScript.Instance.BounceBallEnergy();
		Juice.BallHitBySealy(this);
	}

	//! Something soft (a bumper, a raft, a knock through the ice) sends the ball off with exactly this speed and direction.
	public void Fling(Vector2 velocity)
	{
		currentBounceCount = 0;
		damageCollider.enabled = true;
		rb2d.linearVelocity = velocity;
		lastVelocity = velocity;
		travelDir = velocity.normalized;
	}

	//! Thrown clear of a crowded spot (the deck of the boat): for this long it goes through penguins and does not hurt them.
	public void ThrowClear(Vector2 velocity, float seconds)
	{
		Fling(velocity);
		PassEnemies(seconds);
	}

	//! Wind pushes a flying ball, not one that lies on the water. The aim lines and the landing ring count it in.
	private void FeelWind()
	{
		if (Flow.Wind == 0f || !IsLoose) return;
		// By height, not only by speed: at the top of its flight the ball is slow too, and the ring counts on the wind there.
		float water;
		if (rb2d.linearVelocity.sqrMagnitude < 1f && PlayArea.TryWaterTop(out water) && rb2d.position.y < water + 0.45f) return;
		rb2d.linearVelocity += Vector2.right * Flow.Wind * Time.fixedDeltaTime;
	}

	private void SetKickPass(bool pass)
	{
		foreach (var a in kickPassBall)
			foreach (var b in kickPassSeal)
				if (a != null && b != null) Physics2D.IgnoreCollision(a, b, pass);
	}

	private void EndKickPass()
	{
		SetKickPass(false);
		kickPassBall.Clear();
		kickPassSeal.Clear();
	}

	private void OnEnable() { All.Add(this); }

	public void CollidedWithSeal(Collision2D collision)
	{
		// Held in slow motion for an aimed strike: the touch waits until the player has chosen.
		if (KickAim.Holds(this)) { KickAim.TouchedWhileHeld(); return; }
		if (Time.time < kickPassUntil) return;
		// A leaping Sealy does not bounce the ball away at once: the touch starts the slow-motion aim.
		if (KickAim.StartOnTouch(this)) return;

		PlayerMovement sealy = collision.transform.GetComponentInParent<PlayerMovement>();
		HitBySeal(collision.transform.position, sealy != null ? sealy.MoveVelocity : Vector2.zero);
		LetSealPass(collision.otherCollider, collision.collider);
	}

	//! Sealy hit the ball. The ball flies away from Sealy, but never downward.
	public void HitBySeal(Vector2 sealPosition)
	{
		HitBySeal(sealPosition, Vector2.zero);
	}

	public void HitBySeal(Vector2 sealPosition, Vector2 sealVelocity)
	{
		EndEnemyPass();
		currentBounceCount = 0;
		ApplyTravelDir(SealHitDirection(sealPosition, sealVelocity), true);
		damageCollider.enabled = true;

		PlayerManagerScript.Instance.BounceBallEnergy();
		Juice.BallHitBySealy(this);
	}

	//! Direction the ball leaves in after a hit. A hit from below is unchanged.
	//! A hit from the side or from above used to push the ball level or down, into the water; now it goes up and to the side it was on.
	//! Where a hit sends the ball. Two things, both visible to the player: which side of the ball Sealy touches,
	//! and which way Sealy is swimming. Swim right into the ball and it flies right; swim straight up under it and it
	//! goes straight up. No randomness. It always leaves at least a little upward so it cannot be driven into the water.
	public Vector2 SealHitDirection(Vector2 sealPosition, Vector2 sealVelocity)
	{
		Vector2 away = ((Vector2)this.transform.position - sealPosition).normalized;
		if (away.sqrMagnitude < 0.01f) away = Vector2.up;

		Vector2 dir = away;
		if (sealVelocity.sqrMagnitude > 0.5f * 0.5f)
			dir = Vector2.Lerp(away, sealVelocity.normalized, swimAim).normalized;

		if (dir.y < minimumUpwardHit)
		{
			// Keep the side it was going to; straight down becomes straight up.
			float side = Mathf.Abs(dir.x) < 0.05f ? 0f : Mathf.Sign(dir.x);
			dir = side == 0f ? Vector2.up : new Vector2(side * Mathf.Sqrt(1f - minimumUpwardHit * minimumUpwardHit), minimumUpwardHit);
		}
		return dir.normalized;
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

	public const float HitCooldown = 0.6f;
	private readonly System.Collections.Generic.Dictionary<EnemyManagerScript, float> lastEnemyHit = new System.Collections.Generic.Dictionary<EnemyManagerScript, float>();
	private int recentEnemyHits;
	private float recentSince;

	//! Many enemy hits in a short time means the ball is bouncing around up among the enemies:
	//! send it straight back down toward Sealy.
	private void SendDownIfTrappedUp()
	{
		if (Time.time - recentSince > 1.5f) { recentSince = Time.time; recentEnemyHits = 0; return; }
		if (recentEnemyHits < 4) return;
		recentEnemyHits = 0;
		recentSince = Time.time;
		var seal = PlayerManagerScript.Instance;
		Vector2 target = seal != null ? (Vector2)seal.transform.position : rb2d.position + Vector2.down * 5f;
		Vector2 dir = (target - rb2d.position).normalized;
		if (dir.y > -0.5f) dir = new Vector2(dir.x, -0.5f).normalized;
		rb2d.linearVelocity = dir * initialMoveSpeed * 0.8f;
		UnstickCount++;
	}

	public void CollidedWithDamageable(Collision2D collision)
	{
		Bounce(collision.contacts[0].normal);

		if (collision.gameObject.tag == "Enemy")
		{
			// Damage the enemy, but each enemy only once every HitCooldown seconds: a ball caught between
			// enemies used to hit them again and again (endless combo, stuck at the top).
			var enemy = collision.gameObject.GetComponent<EnemyManagerScript>();
			float last;
			bool fresh = enemy != null && (!lastEnemyHit.TryGetValue(enemy, out last) || Time.time - last >= HitCooldown);
			if (fresh)
			{
				lastEnemyHit[enemy] = Time.time;
				enemy.EnemyIsHit(PowerUps.BallDamage);
				recentEnemyHits++;
			}

			// The crew of a boat stands so close that it would bounce from head to head and beat them all with one hit.
			var boat = collision.gameObject.GetComponentInParent<Boat>();
			if (boat != null) { boat.ThrowClear(this); return; }

			// After an enemy the ball always heads back DOWN toward Sealy (it used to be forced upward,
			// so under a boss it kept flying back into it).
			Vector2 away = (Vector2)transform.position - (Vector2)collision.collider.bounds.center;
			Vector2 rebound;
			if (transform.position.y > collision.collider.bounds.center.y)
			{
				// On top of the enemy: roll off the side it is on, then down (over its head if that side is the wall).
				rebound = RollOff(collision.collider.bounds);
			}
			else
			{
				rebound = Vector2.Reflect(lastVelocity.normalized, collision.contacts[0].normal);
				if (rebound.sqrMagnitude < 0.01f) rebound = away.normalized;
				if (rebound.y > -0.45f) rebound = new Vector2(rebound.x, -0.45f);
			}
			rb2d.linearVelocity = rebound.normalized * initialMoveSpeed * enemyRebound;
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
		// Off walls, crates and enemies the ball keeps 90% of the speed it hit with. It used to take the speed left
		// after the physics contact, which was often almost nothing, so wall shots just dropped.
		curSpeed = byScaledVelocity ? initialMoveSpeed * (Mathf.Pow(bounceForceScaling, currentBounceCount)) : Mathf.Max(rb2d.linearVelocity.magnitude, lastVelocity.magnitude * 0.9f);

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
		// A clean mirror bounce, using the direction it actually hit with. (It used to add up to about 20 degrees of
		// random twist, and used the direction from one frame earlier.)
		Vector2 incoming = lastVelocity.sqrMagnitude > 0.01f ? lastVelocity.normalized : travelDir;
		Vector2 dir = Vector2.Reflect(incoming, normal).normalized;
		// Already heading away from what it touched (a second contact with the same wall): keep going, don't flip back in.
		if (Vector2.Dot(incoming, normal) > 0f)
			dir = incoming;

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

		// Only a ball going almost straight up and down beside a wall is turned, and only a little.
		float inward = -Mathf.Sign(offset);
		if (dir.x * inward >= 0.2f || Mathf.Abs(dir.x) > 0.3f)
			return dir;

		dir.x = inward * 0.3f;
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
		// Resting on a ledge: roll off its nearest edge (pushing down only bounced it back up onto it).
		int n = rb2d.GetContacts(contactsBuffer);
		for (int i = 0; i < n; i++)
		{
			var c = contactsBuffer[i].collider;
			if (c == null || c.bounds.center.y > rb2d.position.y) continue;
			bool walled;
			float edge = OpenSide(c.bounds, out walled);   // never the edge that touches a wall
			if (walled) PassEnemies(0.5f);
			rb2d.linearVelocity = new Vector2(edge * 0.95f, 0.3f).normalized * initialMoveSpeed * 0.5f;
			UnstickCount++;
			return;
		}
		Rect area;
		float centre = PlayArea.TryGet(out area) ? area.center.x : 0f;
		float side = Mathf.Abs(rb2d.position.x - centre) > 0.3f ? -Mathf.Sign(rb2d.position.x - centre) : 0f;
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
		if (GetComponent<BallAimGuide>() == null) gameObject.AddComponent<BallAimGuide>();
		if (GetComponent<BallLandingMarker>() == null) gameObject.AddComponent<BallLandingMarker>();
		if (GetComponent<BallSkin>() == null) gameObject.AddComponent<BallSkin>();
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
		All.Remove(this);
		EndEnemyPass();
		EndKickPass();
		EndSealPass();
	}

	/// <summary>A script holds the ball in the air (the bubble in level 2): none of the "never stuck" helpers move it.</summary>
	[System.NonSerialized] public bool Held;

	private void FixedUpdate()
	{
		if (Held) return;
		if (passBallCollider != null && Time.time >= passUntil)
			EndSealPass();
		if (kickPassBall.Count > 0 && Time.time >= kickPassUntil)
			EndKickPass();
		if (enemyPassBall.Count > 0 && Time.time >= enemyPassUntil)
			EndEnemyPass();

		RescueFromWater();
		FeelWind();
		lastVelocity = rb2d.linearVelocity;
		KeepInPlayArea();
		UnstickIfResting();
		SendDownIfTrappedUp();
		RollOffEnemyHead();
		FreeIfTrapped();
	}

	//! A ball sitting on top of an enemy (it can't hit it again yet) rolls off the side and drops.
	private readonly ContactPoint2D[] contactsBuffer = new ContactPoint2D[8];
	private float onEnemyTime;
	private void RollOffEnemyHead()
	{
		int n = rb2d.GetContacts(contactsBuffer);
		Collider2D under = null;
		for (int i = 0; i < n; i++)
		{
			var c = contactsBuffer[i].collider;
			if (c != null && c.CompareTag("Enemy") && rb2d.position.y > c.bounds.center.y) { under = c; break; }
		}
		if (under == null || rb2d.linearVelocity.y < -2f) { onEnemyTime = 0f; return; }
		onEnemyTime += Time.fixedDeltaTime;
		if (onEnemyTime < 0.3f) return;
		onEnemyTime = 0f;
		rb2d.linearVelocity = RollOff(under.bounds).normalized * initialMoveSpeed * 0.6f;
		UnstickCount++;
	}

	// ------------------------------------------------------------------ never stuck

	private const float BallRoom = 0.75f;      // the ball needs this much space between an enemy and the wall

	//! The side of an object the ball can leave by: the side it is on, unless the wall is right there.
	//! (A ball on a penguin beside the wall used to be pushed at the wall for ever.)
	private float OpenSide(Bounds b, out bool walled)
	{
		float side = rb2d.position.x >= b.center.x ? 1f : -1f;
		walled = false;
		Rect area;
		if (!PlayArea.TryGet(out area)) return side;
		float gap = side > 0f ? area.xMax - b.max.x : b.min.x - area.xMin;
		if (gap >= BallRoom) return side;
		walled = true;
		return rb2d.position.x >= area.center.x ? -1f : 1f;
	}

	//! Direction off the top of an enemy: down beside it, or a small hop toward the middle when the wall is in the way.
	private Vector2 RollOff(Bounds enemy)
	{
		bool walled;
		float side = OpenSide(enemy, out walled);
		if (!walled) return new Vector2(side * 0.8f, -0.6f);
		PassEnemies(0.5f);
		return new Vector2(side * 0.75f, 0.65f);
	}

	private float enemyPassUntil;
	private readonly System.Collections.Generic.List<Collider2D> enemyPassBall = new System.Collections.Generic.List<Collider2D>();
	private readonly System.Collections.Generic.List<Collider2D> enemyPassOthers = new System.Collections.Generic.List<Collider2D>();

	//! For a moment the ball goes through enemies, so a freed ball cannot be caught again at once. Sealy's next hit ends it.
	private void PassEnemies(float seconds)
	{
		EndEnemyPass();
		enemyPassUntil = Time.time + seconds;
		enemyPassBall.AddRange(GetComponentsInChildren<Collider2D>());
		foreach (var e in FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None))
			enemyPassOthers.AddRange(e.GetComponentsInChildren<Collider2D>());
		SetEnemyPass(true);
	}

	private void EndEnemyPass()
	{
		if (enemyPassBall.Count == 0) return;
		SetEnemyPass(false);
		enemyPassBall.Clear();
		enemyPassOthers.Clear();
	}

	private void SetEnemyPass(bool pass)
	{
		foreach (var a in enemyPassBall)
			foreach (var b in enemyPassOthers)
				if (a != null && b != null) Physics2D.IgnoreCollision(a, b, pass);
	}

	private Vector2 trapSpot;
	private float trapTime;
	private const float TrapSeconds = 2.5f, TrapRadius = 0.8f;
	public int FreedCount { get; private set; }

	//! Last safety net, whatever the cause: a ball that stays in one small spot above the water is sent to the open middle.
	private void FreeIfTrapped()
	{
		float water;
		bool nearWater = PlayArea.TryWaterTop(out water) && rb2d.position.y < water + 0.9f;
		if (nearWater || rb2d.bodyType != RigidbodyType2D.Dynamic || KickAim.Holds(this)
			|| (rb2d.position - trapSpot).sqrMagnitude > TrapRadius * TrapRadius)
		{
			trapSpot = rb2d.position;
			trapTime = 0f;
			return;
		}
		trapTime += Time.fixedDeltaTime;
		if (trapTime < TrapSeconds) return;
		trapTime = 0f;
		Rect area;
		float side = PlayArea.TryGet(out area) && rb2d.position.x > area.center.x ? -1f : 1f;
		if (FreedCount % 2 == 1 && Mathf.Abs(rb2d.position.x - area.center.x) < 0.8f) side = -side;   // the middle: try both ways
		PassEnemies(0.8f);
		rb2d.linearVelocity = new Vector2(side * 0.9f, 0.45f).normalized * initialMoveSpeed * 0.7f;
		FreedCount++;
		UnstickCount++;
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
			rb2d.AddForce(Vector2.up * initialMoveSpeed * rescuePopStrength, ForceMode2D.Impulse);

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
			// It used to get a random sideways kick; a resting ball now just stays put.
			rb2d.WakeUp();
		}
	}
}
