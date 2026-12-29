using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class PlayerMovement : MonoBehaviour
{
	public static PlayerMovement instance;


	[SerializeField] private float movementSpeed = 5.0f;
	[SerializeField] private float sinkSpeed = 1.0f;
	[SerializeField] private float frontCheckDistance = 0.7f;
	[SerializeField] private LayerMask wallDetectionMask;
	[SerializeField] private LayerMask waterSurfaceDetectionMask;

	[Header("Jump and air control")]
	[Tooltip("Upward speed when Sealy leaps out of the water.")]
	[SerializeField] private float jumpSpeed = 6.5f;
	[Tooltip("Gravity in the air while the stick is not pulled down.")]
	[SerializeField] private float airGravity = 1.1f;
	[Tooltip("Gravity while the stick is pulled down: Sealy dives back into the water fast.")]
	[SerializeField] private float diveGravity = 4f;
	[Tooltip("Sideways speed in the air, as a share of the swim speed.")]
	[SerializeField] private float airSteer = 0.9f;
	[Tooltip("Seconds after landing before Sealy can leap again.")]
	[SerializeField] private float jumpCooldown = 1.2f;
	[Header("Momentum swimming")]
	[Tooltip("How fast Sealy speeds up toward where the stick points (units per second, per second).")]
	[SerializeField] private float swimAccel = 9f;
	[Tooltip("How fast Sealy glides to a stop after the stick is let go.")]
	[SerializeField] private float swimGlide = 3.2f;
	[Tooltip("How fast an idle Sealy settles down onto the sand.")]
	[SerializeField] private float idleSink = 0.7f;
	[Tooltip("Upward swim speed needed to burst out of the water. Slower than this, Sealy stays at the top.")]
	[SerializeField] private float launchSpeed = 2.8f;
	[Tooltip("Leap speed out of the water, as a share of the upward swim speed.")]
	[SerializeField] private float launchBoost = 1.6f;
	[Tooltip("How far under the surface line Sealy's middle floats. 0 puts the waterline at Sealy's neck: head out, body in.")]
	[SerializeField] private float floatDepth = 0f;
	[Tooltip("Let go higher than this far under the floating height and Sealy bobs back up to float; deeper, Sealy settles onto the sand.")]
	[SerializeField] private float floatPullDepth = 2.6f;
	[Tooltip("How fast a let-go Sealy rises back up to float.")]
	[SerializeField] private float idleRise = 0.9f;
	[Tooltip("Seconds after splashing down before Sealy can burst out again.")]
	[SerializeField] private float relaunchDelay = 0.35f;
	[Tooltip("Share of the fall speed Sealy keeps when diving into the water.")]
	[SerializeField] private float diveCarry = 0.7f;

	[Tooltip("Stuns from crates, mines and the camera move last this share of their set time.")]
	[SerializeField] private float stunTimeScale = 0.6f;

	private Vector2 currentDirection = Vector2.zero;
	public Vector2Update OnMoveDirectionUpdated;
	public SimpleEvent OnStunned;
	public SimpleEvent OnStunRecover;
	public SimpleEvent OnBounce;

	//! Fields for stun
	private bool stunned;
	private float stunTimeElapsed;
	private float totalStunDuration;
	private Coroutine stunCoroutine;

	[SerializeField] public bool isJumping = false;
	public GameObject exitwaterBodytrigger;
	public GameObject enterwaterBodytrigger;
	public GameObject WallColision;
	public GameObject JumpColdown;

	[SerializeField] private bool CheckWater = true;
	private bool isDrive = false;
	private Rigidbody2D rd2d;

	float pushUpForceFromBarrier = 2.0f;
	float pushSideWaysForceOnCollidingWithPenguin = 2.0f;

	//Use to Stop Sealy Swim in air
	public GameObject tapZone;
	public bool inAir = false;

	//! True while the drag stick is steering, so the "switch direction" energy is charged once per drag, not every frame
	private bool steering;

	//! Sealy can be steered whenever not stunned: swimming in the water, or left/right and dive in the air
	public bool CanSteer => !stunned;
	public bool Stunned => stunned;
	/// <summary>True while Sealy is leaping above the water.</summary>
	public bool InAir => inAir;

	//! Stick's sideways push while in the air, and whether it is pulled down to dive
	private float airInputX;
	private bool diving;
	private float jumpTime;

	//! While the jump is cooling down Sealy is held this far under the surface
	private const float surfaceHoldDepth = 0.65f;
	private Coroutine outWaterRoutine;
	private bool landing;
	private float sunkInAirTime;

	// Momentum swimming: Sealy's own speed in the water, and sideways speed in the air.
	private Vector2 swimVelocity;
	private float airVelocityX;
	private float landTime = -10f;
	private Vector2 lastSwimFrom, lastSwimStep;

	/// <summary>How Sealy is moving right now, in the water or in the air. The ball uses it to aim hits.</summary>
	public Vector2 MoveVelocity { get { return Dashing ? dashVelocity : inAir ? new Vector2(airVelocityX, rd2d.linearVelocity.y) : swimVelocity; } }

	/// <summary>Sealy's speed in the water (zero in the air).</summary>
	public Vector2 SwimVelocity { get { return swimVelocity; } }
	/// <summary>Full swimming speed, and the upward speed Sealy needs to leap out of the water (for the speed dial).</summary>
	public float TopSpeed { get { return movementSpeed * Seals.SwimSpeed; } }
	public float LeapSpeed { get { return launchSpeed; } }

	// A straight shot to a chosen spot (Secelia's abilities, Tuf's body slam), in the water, in the air or from one into the other.
	private Vector2 dashVelocity;
	private float dashLeft;
	private bool dashFlat;
	/// <summary>True while Sealy shoots straight to a spot; the stick and gravity wait.</summary>
	public bool Dashing { get; private set; }






	private void Awake()
	{
		rd2d = transform.GetComponent<Rigidbody2D>();
	}

	public void SetPlayerMoveDirection(Vector2 _targetPoint)
	{
		if (stunned)
		{
			Debug.Log("Player character is stunned, cannot set move location");
			return;
		}

		PlayerManagerScript.Instance.TogglePlayerMoving(true);
		PlayerManagerScript.Instance.SwitchDirectionEnergy();

		currentDirection = (_targetPoint - (Vector2)this.transform.position).normalized;
		RotateToDirection();
	}

	//! Steer with the drag stick. _direction is the stick's push: its angle is where Sealy swims, its length (0 to 1) is how fast.
	//! Call every frame while the stick is held, and ReleaseMoveInput when it is let go.
	public bool SetMoveInput(Vector2 _direction)
	{
		if (stunned)
			return false;

		if (inAir)
		{
			steering = true;
			airInputX = Mathf.Clamp(_direction.x, -1f, 1f);
			diving = _direction.y < -0.35f;
			return true;
		}

		if (!steering)
		{
			steering = true;
			PlayerManagerScript.Instance.SwitchDirectionEnergy();
		}

		PlayerManagerScript.Instance.TogglePlayerMoving(true);

		// Sealy turns toward where it is actually going (SwimMove), not where the stick points.
		currentDirection = Vector2.ClampMagnitude(_direction, 1f);
		OnMoveDirectionUpdated?.Invoke(currentDirection);
		return true;
	}

	//! The drag stick was let go: Sealy stops and waits. In the air Sealy keeps the jump's sideways speed until landing.
	public void ReleaseMoveInput()
	{
		steering = false;

		if (inAir)
		{
			diving = false;
			return;
		}

		StopPlayer();
		PlayerManagerScript.Instance.TogglePlayerMoving(false);
	}

	//! Apply stun duration. Player would be stunned as long as the stun time elapsed is less than the total stun duration.
	//! Calling this method while the player is stunned would not refresh the elapsed duration
	public void ApplyStun(float _duration)
	{
		//if (!PlayerManagerScript.Instance.isInvulnerable) //adding the invulnerability part to prevent stuns

		EndDash();
		PlayerManagerScript.Instance.TogglePlayerMoving(false);
		PlayerManagerScript.Instance.StunnedEnergyLost();

		_duration *= stunTimeScale;

		if (totalStunDuration < _duration)
		{
			totalStunDuration = _duration;
		}

		if (stunCoroutine == null)
		{
			stunCoroutine = StartCoroutine(ProcessStun());
		}

		OnStunned?.Invoke();
		Juice.PlayerStunned();

		StopPlayer();



	}

	public void StopPlayer()
	{
		currentDirection = Vector2.zero;
	}

	public void WallCollision(Collision2D collision)
	{
		//! Don't react from colliding with ball. Seal would still bounce off when they hit water
		if (!collision.transform.CompareTag("Ball") && !collision.transform.CompareTag("Item"))
		{
			Bounce(collision.contacts[0].normal);
		}

		// Player bounce off the bomb.
		if (collision.gameObject.name.Contains("Bomb"))
		{
			Bounce(collision.contacts[0].normal);
		}
	}


	


	void ifIsJumping()
    {
		if (isJumping == true)
		{
			jump();
		}

	}

	void ifIsDriving()
    {
		if (isDrive == true)
		{
			drive();
		}
	}


	private void Update()
	{

		ifIsJumping();
		ifIsDriving();

		stunnedOrMove(); //stunned or move was under fixedupdate

		RecoverIfSunkInAir();

	}

	//! However Sealy got there (pushed by a crate, a spear, the level moving up), Sealy never leaves the walls, floor or ceiling.
	private void LateUpdate()
	{
		bool moved;
		Vector2 inside = PlayArea.Clamp(transform.position, 0.32f, out moved);
		if (!moved)
			return;

		Vector2 v = rd2d.linearVelocity;
		if (!Mathf.Approximately(inside.x, transform.position.x)) { v.x = 0f; swimVelocity.x = 0f; airVelocityX = 0f; }
		if (!Mathf.Approximately(inside.y, transform.position.y)) { v.y = 0f; swimVelocity.y = 0f; }
		transform.position = new Vector3(inside.x, inside.y, transform.position.z);
		rd2d.position = inside;
		rd2d.linearVelocity = v;
	}

	//! The level is about to move up: forget any jump, landing or stun so Sealy can be placed safely in the water.
	public void ResetForTransition()
	{
		StopAllCoroutines();
		stunCoroutine = null;
		outWaterRoutine = null;
		stunned = false;
		stunTimeElapsed = 0f;
		totalStunDuration = 0f;
		Dashing = false;

		inAir = false;
		landing = false;
		isJumping = false;
		isDrive = false;
		diving = false;
		steering = false;
		CheckWater = true;

		rd2d.gravityScale = 0f;
		rd2d.linearVelocity = Vector2.zero;
		rd2d.angularVelocity = 0f;
		if (exitwaterBodytrigger != null) exitwaterBodytrigger.SetActive(true);
		if (enterwaterBodytrigger != null) enterwaterBodytrigger.SetActive(false);
		if (WallColision != null) WallColision.SetActive(false);
		if (JumpColdown != null) JumpColdown.SetActive(true);
		swimVelocity = Vector2.zero;
		airVelocityX = 0f;
		lastSwimStep = Vector2.zero;

		StopPlayer();
		transform.rotation = Quaternion.identity;
		if (PlayerManagerScript.Instance != null) PlayerManagerScript.Instance.TogglePlayerMoving(false);
	}

	//! The level finished moving up: the jump gets ready after the usual wait.
	public void AfterTransition()
	{
		// A hit taken while the level was moving must not freeze Sealy at the start of the new part.
		if (stunCoroutine != null) StopCoroutine(stunCoroutine);
		stunCoroutine = null;
		stunned = false;
		stunTimeElapsed = 0f;
		totalStunDuration = 0f;
		isJumping = false;
		swimVelocity = Vector2.zero;
		lastSwimStep = Vector2.zero;
	}


    private void stunnedOrMove()
    {
		if (stunned)
		{
			PlayerSink();
		}
		else
		{
			PlayerMove();
		}

	}

	//changing FixedUpdate to Update
	private void FixedUpdate()
	{
		
	}


	//public float speed;
	//public Vector2 lastclickpos;
	//bool moving;
	private void PlayerMove()
	{
		if (Dashing)
		{
			DashMove();
			return;
		}

		if (inAir)
		{
			AirMove();
			return;
		}

		SwimMove();
		//if (Input.GetMouseButtonDown(1))
		//{

		//    lastclickpos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
		//    moving = true;
		//}
		//if (moving && (Vector2)transform.position != lastclickpos)
		//{
		//    float step = speed * Time.deltaTime;
		//    transform.position = Vector2.MoveTowards(transform.position, lastclickpos, step);
		//    updateanimation();
		//}
		//else
		//{
		//    moving = false;
		//}
	}

	//private void updateanimation()
	//{
	//    float distance = Vector2.Distance(transform.position, lastclickpos);
	//    //animator.SetFloat("distance", distance);
	//    if (distance > 0.01)
	//    {
	//        Vector3 direction = transform.position - new Vector3(lastclickpos.x, lastclickpos.y, transform.position.z);
	//        float angle = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
	//        //animator.SetFloat("angle", angle);
	//    }

	//}

	//! For 3 seconds after a jump Sealy cannot jump again. With taps Sealy bounced off the surface and swam away.
	//! With the stick held up Sealy would keep pushing, slip through the thin surface and swim around in the air,
	//! so during that wait the surface is a ceiling. Once the jump is ready again Sealy rises the last bit and jumps.
	private void KeepUnderClosedSurface()
	{
		if (!steering || inAir || isJumping || exitwaterBodytrigger == null || JumpColdown == null)
			return;

		if (JumpColdown.activeSelf)
			return;

		float ceiling = exitwaterBodytrigger.transform.position.y - surfaceHoldDepth;
		if (this.transform.position.y > ceiling)
			this.transform.position = new Vector3(this.transform.position.x, ceiling, this.transform.position.z);
	}

	//! The line Sealy bursts out of and splashes back into.
	private float SurfaceY()
	{
		if (exitwaterBodytrigger != null)
			return exitwaterBodytrigger.transform.position.y;
		float y;
		return PlayArea.TryWaterTop(out y) ? y : float.MaxValue;
	}

	//! Worm-style swimming. Sealy speeds up toward where the stick points and keeps gliding after it is let go.
	//! Swim up fast and Sealy bursts out of the water; reach the top slowly and Sealy just floats there.
	//! Left alone, Sealy slows down and settles onto the sand. Walls and the sand stop Sealy, nothing else does.
	private void SwimMove()
	{
		float dt = Time.deltaTime;
		bool pushing = currentDirection.sqrMagnitude > 0.0025f;

		if (pushing)
		{
			swimVelocity = Vector2.MoveTowards(swimVelocity, currentDirection * TopSpeed, swimAccel * dt);
		}
		else
		{
			// Glide to a stop. Near the top Sealy bobs back up to float; down by the sand Sealy settles on it.
			bool nearTop = transform.position.y > SurfaceY() - floatDepth - floatPullDepth;
			Vector2 drift = nearTop ? Vector2.up * idleRise : Vector2.down * idleSink;
			swimVelocity = Vector2.MoveTowards(swimVelocity, drift, swimGlide * dt);
		}

		// Knocks from enemies and barriers still move Sealy, then fade.
		rd2d.linearVelocity = Vector2.MoveTowards(rd2d.linearVelocity, Vector2.zero, 8f * dt);

		// Pressed against a wall or the sand: that part of the speed is gone, so turning back is instant.
		if (lastSwimStep.sqrMagnitude > 0f)
		{
			Vector2 actual = (Vector2)transform.position - lastSwimFrom;
			if (Mathf.Abs(lastSwimStep.x) > 0.001f && actual.x / lastSwimStep.x < 0.3f) swimVelocity.x = 0f;
			if (Mathf.Abs(lastSwimStep.y) > 0.001f && actual.y / lastSwimStep.y < 0.3f && swimVelocity.y < 0f) swimVelocity.y = 0f;
		}

		// A current carries Sealy along, whatever the stick says.
		Vector3 next = transform.position + (Vector3)((swimVelocity + Vector2.right * Flow.Current) * dt);
		float top = SurfaceY() - floatDepth;
		floating = false;

		// Ice, a boat or a raft over Sealy's head: no way out here, unless Sealy breaks it.
		var lid = Lid.Over(next.x);
		if (lid != null)
		{
			float under = SurfaceY() - lid.Depth - 0.3f;
			bool fromBelow = transform.position.y <= under + 0.05f;
			if (next.y > under && (!fromBelow || lid.Stops(this, swimVelocity.y)))
			{
				next.y = Mathf.Max(under, Mathf.Min(next.y, transform.position.y - 3f * dt));   // came in from the side: slides under it
				swimVelocity.y = Mathf.Min(swimVelocity.y, 0f);
			}
		}
		// Wider than the bob, so a bob dip still counts; swimming down leaves the float.
		if (next.y > top - 0.08f && swimVelocity.y > -0.6f)
		{
			if (swimVelocity.y >= launchSpeed && Time.time - landTime > relaunchDelay)
			{
				transform.position = next;
				Launch();
				return;
			}
			// Floating: head out of the water, body in, bobbing gently.
			floating = true;
			next.y = top + Mathf.Sin(Time.time * 2.6f) * 0.035f;
			swimVelocity.y = Mathf.Min(swimVelocity.y, 0f);
		}
		lastSwimFrom = transform.position;
		lastSwimStep = (Vector2)(next - transform.position);
		transform.position = next;

		if (floating)
		{
			// Upright, leaning into a sideways swim and rocking a little with the bob.
			float lean = Mathf.Clamp(-swimVelocity.x * 9f, -32f, 32f) + Mathf.Sin(Time.time * 2.6f + 1f) * 4f;
			transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, 0f, lean), 1f - Mathf.Exp(-10f * dt));
		}
		else if (swimVelocity.sqrMagnitude > 0.25f)
			FaceAlong(swimVelocity, 12f);
		else
			transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.identity, 1f - Mathf.Exp(-2.5f * dt));
	}

	private bool floating;

	/// <summary>True while Sealy floats at the top with its head out of the water.</summary>
	public bool Floating { get { return floating; } }

	//! Leap out with the speed Sealy had: a fast swim up goes high, a slanted one goes far.
	private void Launch()
	{
		lastSwimStep = Vector2.zero;
		CheckWater = false;
		inAir = true;
		diving = false;
		jumpTime = Time.time;
		ForgetResting();
		airVelocityX = swimVelocity.x;
		airInputX = currentDirection.x;
		rd2d.gravityScale = airGravity;
		rd2d.linearVelocity = Vector2.up * Mathf.Min(swimVelocity.y * launchBoost, jumpSpeed * 1.15f) * Seals.LeapBoost;
		swimVelocity = Vector2.zero;
		Juice.WaterExit(transform.position);
	}

	/// <summary>
	/// Shoots straight towards a spot, at most `reach` far. A dizzy Sealy wakes up first. False if there is nowhere to go.
	/// Flat: lying on one side instead of head first (Tuf's body slam).
	/// </summary>
	public bool Dash(Vector2 target, float speed, float reach, bool flat = false)
	{
		Vector2 way = target - (Vector2)transform.position;
		if (!isActiveAndEnabled || way.sqrMagnitude < 0.01f)
			return false;

		if (stunned || stunCoroutine != null)
		{
			if (stunCoroutine != null) StopCoroutine(stunCoroutine);
			stunCoroutine = null;
			stunned = false;
			stunTimeElapsed = 0f;
			totalStunDuration = 0f;
			OnStunRecover?.Invoke();
		}

		Dashing = true;
		dashFlat = flat;
		dashVelocity = way.normalized * speed;
		dashLeft = Mathf.Min(way.magnitude, reach);
		floating = false;
		diving = false;
		lastSwimStep = Vector2.zero;
		rd2d.gravityScale = 0f;
		rd2d.linearVelocity = Vector2.zero;
		return true;
	}

	private void DashMove()
	{
		float step = Mathf.Min(dashVelocity.magnitude * Time.deltaTime, dashLeft);
		dashLeft -= step;
		transform.Translate(dashVelocity.normalized * step, Space.World);
		rd2d.linearVelocity = Vector2.zero;
		FaceAlong(dashFlat ? Vector2.right : dashVelocity, 30f);

		float over = transform.position.y - SurfaceY();
		// A shot like this goes through any ice.
		if (Mathf.Abs(over) < 0.6f)
		{
			var ice = Lid.Over(transform.position.x) as Ice;
			if (ice != null) ice.Break();
		}
		if (!inAir && over > 0.05f && dashVelocity.y > 0f)
		{
			// Out of the water: from here on it is a leap.
			CheckWater = false;
			inAir = true;
			jumpTime = Time.time;
			airInputX = 0f;
			Juice.WaterExit(transform.position);
		}
		else if (inAir && over < -0.05f && dashVelocity.y < 0f)
		{
			EndDash();
			Land();
			// A belly landing stops at the top, still flat, and then turns upright; a dive swims on.
			if (dashFlat) swimVelocity = Vector2.down * 0.4f;
			return;
		}

		if (dashLeft <= 0.001f)
			EndDash();
	}

	//! Keep a little of the speed, so the shot ends in a soft arc or a glide and not dead still.
	private void EndDash()
	{
		if (!Dashing)
			return;

		Dashing = false;
		if (inAir)
		{
			ForgetResting();
			airVelocityX = dashVelocity.x * 0.2f;
			rd2d.gravityScale = airGravity;
			rd2d.linearVelocity = Vector2.up * dashVelocity.y * 0.2f;
		}
		else
		{
			swimVelocity = Vector2.ClampMagnitude(dashVelocity, dashFlat ? 0.4f : movementSpeed);
		}
	}

	private void FaceAlong(Vector2 direction, float turnRate)
	{
		float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
		Quaternion goal = Quaternion.Euler(0f, 0f, angle);
		transform.rotation = Quaternion.Slerp(transform.rotation, goal, 1f - Mathf.Exp(-turnRate * Time.deltaTime));
	}

	//! In the air the stick steers left and right, and pulling it down dives back into the water faster.
	//! Sealy lands as soon as it falls back to the water surface.
	private void AirMove()
	{
		// Sideways speed carries over from the swim; the stick bends it.
		if (steering)
			airVelocityX = Mathf.MoveTowards(airVelocityX, airInputX * airSteer * movementSpeed, 5f * Time.deltaTime);
		this.transform.Translate(Vector3.right * airVelocityX * Time.deltaTime, Space.World);
		rd2d.gravityScale = diving ? diveGravity : airGravity;
		rd2d.linearVelocity = new Vector2(0f, rd2d.linearVelocity.y);

		Vector2 velocity = new Vector2(airVelocityX, rd2d.linearVelocity.y);
		if (velocity.sqrMagnitude > 0.01f)
			FaceAlong(velocity, 18f);

		if (!landing && Time.time - jumpTime > 0.15f && rd2d.linearVelocity.y <= 0f)
		{
			// Coming down on ice, a boat or a raft.
			float over = transform.position.y - SurfaceY();
			var lid = over > -0.3f ? Lid.Over(transform.position.x) : null;
			if (lid != null && over <= lid.Height + 0.3f && lid.Lands(this)) return;
		}

		if (!landing && Time.time - jumpTime > 0.15f && rd2d.linearVelocity.y <= 0f && this.transform.position.y <= SurfaceY())
		{
			Land();
			return;
		}
		HopOffIfResting();
	}

	/// <summary>Knocked away in the air, by a bumper for example.</summary>
	public void Knock(Vector2 velocity)
	{
		if (!inAir) return;
		airVelocityX = velocity.x;
		rd2d.linearVelocity = Vector2.up * velocity.y;
		ForgetResting();
	}

	/// <summary>A small hop to one side (-1 left, 1 right), off something Sealy cannot land on.</summary>
	public void HopOff(float side)
	{
		Knock(new Vector2(side * 2.8f, 3.2f));
		SquishySealy.Poke(0.25f);
	}

	private float restY, restSince;
	private int hops;
	private readonly ContactPoint2D[] resting = new ContactPoint2D[8];

	/// <summary>How long Sealy has not moved up or down in the air: over 0.25 s means lying on something.</summary>
	public float RestingFor { get { return inAir ? Time.time - restSince : 0f; } }

	//! A new flight starts. With the height and time of the last one still in memory, a leap that passed the same height
	//! counted as "lying there for seconds" and turned into a small hop to the side.
	private void ForgetResting()
	{
		restY = float.NegativeInfinity;
		restSince = Time.time;
	}

	//! Came down on a penguin's head (or anything else above the water): Sealy could not fall any further and stayed there.
	//! Hop off towards the middle. If that did not help twice, fall through whatever is in the way.
	private void HopOffIfResting()
	{
		float y = transform.position.y;
		if (Mathf.Abs(y - restY) > 0.03f || y <= SurfaceY() + 0.05f)
		{
			restY = y;
			restSince = Time.time;
			return;
		}
		// Really lying on something, not just the still moment at the top of a leap (that one can take 0.2 s on a slow phone).
		float still = Time.time - restSince;
		if (still < 0.25f || (still < 0.6f && rd2d.GetContacts(resting) == 0))
			return;

		restSince = Time.time;
		hops++;
		Rect area;
		float middle = PlayArea.TryGet(out area) ? area.center.x : 0f;
		airVelocityX = Mathf.Sign(middle - transform.position.x) * 2.4f;
		rd2d.linearVelocity = Vector2.up * 3f;
		SquishySealy.Poke(0.25f);
		if (hops <= 2)
			return;

		int n = rd2d.GetContacts(resting);
		for (int i = 0; i < n; i++)
			Physics2D.IgnoreCollision(resting[i].collider, resting[i].otherCollider, true);
	}

	//! Back in the water: stop falling at once, keep swimming the way the stick points.
	private void Land()
	{
		if (landing)
			return;

		if (outWaterRoutine != null)
		{
			StopCoroutine(outWaterRoutine);
			outWaterRoutine = null;
		}

		inAir = false;
		diving = false;
		hops = 0;
		CheckWater = true;
		landTime = Time.time;
		lastSwimStep = Vector2.zero;
		// Dive in with the speed of the fall and keep gliding sideways.
		swimVelocity = new Vector2(airVelocityX, Mathf.Min(rd2d.linearVelocity.y, -1.2f) * diveCarry);
		rd2d.gravityScale = 0f;
		rd2d.linearVelocity = Vector2.zero;
		airVelocityX = 0f;
		if (!steering)
			StopPlayer();

		Juice.WaterEnter(transform.position);
	}

	//! Safety net. A jump shorter than 1 second (Sealy bumped something on the way up) drops Sealy back through the surface
	//! before the "landed" trigger is switched on. Sealy then sank to the bottom still counted as in the air and could not be steered again.
	//! If Sealy is well under water but still "in the air", land now.
	private void RecoverIfSunkInAir()
	{
		if (!inAir || landing || exitwaterBodytrigger == null)
		{
			sunkInAirTime = 0f;
			return;
		}

		bool wellUnderWater = this.transform.position.y < exitwaterBodytrigger.transform.position.y - 0.8f;
		sunkInAirTime = wellUnderWater ? sunkInAirTime + Time.deltaTime : 0f;

		if (sunkInAirTime < 0.5f)
			return;

		sunkInAirTime = 0f;
		Land();
	}

	private void PlayerSink()
	{
		swimVelocity = Vector2.MoveTowards(swimVelocity, Vector2.zero, 6f * Time.deltaTime);
		Debug.DrawRay(this.transform.position, Vector2.down * 0.6f, Color.white);
		var hit = Physics2D.Raycast(this.transform.position, Vector2.down, 0.6f, wallDetectionMask);
		if (!hit)
		{
			this.transform.Translate(Vector3.down * sinkSpeed * Time.deltaTime, Space.World);
		}
	}

	private bool CheckForWall()
	{
		RaycastHit2D hit = Physics2D.Raycast(this.transform.position, currentDirection, frontCheckDistance, wallDetectionMask.value);
		if (hit)
		{
			Debug.Log("Hit wall");
			Debug.DrawRay(this.transform.position, currentDirection * 10f, Color.red, 3.0f);

			var r = currentDirection - (2 * (Vector2.Dot(currentDirection, hit.normal.normalized))) * hit.normal.normalized;

			Debug.DrawRay(hit.point, r * 10f, Color.white, 3f);

			currentDirection = r.normalized;

			RotateToDirection();
		}

		return hit;
	}

	private void RotateToDirection()
	{
		var angle = Mathf.Atan2(currentDirection.y, currentDirection.x) * Mathf.Rad2Deg;

		this.transform.rotation = Quaternion.Euler(new Vector3(0, 0, angle - 90));

		OnMoveDirectionUpdated?.Invoke(currentDirection);
	}

	private void Bounce(Vector2 collisionNormal)
	{
		currentDirection = Vector2.Reflect(currentDirection, collisionNormal);
		if (Vector2.Dot(swimVelocity, collisionNormal) < 0f)
			swimVelocity = Vector2.Reflect(swimVelocity, collisionNormal) * 0.6f;

		RotateToDirection();

		OnBounce?.Invoke();
	}
	private IEnumerator ProcessStun()
	{
		//if (!PlayerManagerScript.Instance.isInvulnerable) //if you're not invulnerable process the stun


		do
		{
			stunned = stunTimeElapsed < totalStunDuration;
			yield return null;
			stunTimeElapsed += Time.deltaTime;
		} while (stunned);

		stunTimeElapsed = 0;
		totalStunDuration = 0;

		stunCoroutine = null;

		OnStunRecover?.Invoke();

	}

	private void OnTriggerEnter2D(Collider2D collision)
	{
		// Leaving the water is decided by swim speed (SwimMove), landing by height (AirMove). The surface triggers are not used.


	}







	IEnumerator OutWater()
	{
		yield return new WaitForSeconds(1.0f);
		exitwaterBodytrigger.SetActive(false);
		enterwaterBodytrigger.SetActive(true);
		CheckWater = false;
		outWaterRoutine = null;
	}

	IEnumerator InWater()
	{
		landing = true;
		yield return new WaitForSeconds(0.4f);
		landing = false;
		exitwaterBodytrigger.SetActive(true);
		enterwaterBodytrigger.SetActive(false);
		WallColision.SetActive(true);
		JumpColdown.SetActive(false);
		isDrive = true;
		CheckWater = true;
	}

	IEnumerator JColdown()//jumpcooldown
	{
		yield return new WaitForSeconds(jumpCooldown);
		WallColision.SetActive(false);//false
		JumpColdown.SetActive(true);//true
	}
	//public void JColdowns()//jumpcooldown
	//{
	//	WallColision.SetActive(true);//false
	//	JumpColdown.SetActive(false);//true
	//}

	private void OnCollisionEnter2D(Collision2D other) //Code to push Sealy up once he hits the barrier
	{

		if (other.gameObject.tag == TagManager.BARRIER_TAG)
		{
			print("barrier is touched!");
			rd2d.linearVelocity = new Vector2(rd2d.linearVelocity.x, rd2d.linearVelocity.y + pushUpForceFromBarrier);

		}


		/*if it collides with the enemy, throw sealy back a little*/
		if (other.gameObject.tag == TagManager.ENEMY_TAG)
		{
			print("collided with enemy");

			if (Random.Range(0, 2) > 0)
			{
				//right
				rd2d.linearVelocity = new Vector2(rd2d.linearVelocity.x + pushSideWaysForceOnCollidingWithPenguin, rd2d.linearVelocity.y );
				
			}

			else
			{//left

				rd2d.linearVelocity = new Vector2(rd2d.linearVelocity.x - pushSideWaysForceOnCollidingWithPenguin, rd2d.linearVelocity.y);
			}
		}


	}




	

	
	private void jump()
	{
		CheckWater = false;
		rd2d.linearVelocity = Vector2.up * jumpSpeed;
		rd2d.gravityScale = airGravity;
		isJumping = false;
		airInputX = currentDirection.x;
		diving = false;
		jumpTime = Time.time;
		ForgetResting();
		Juice.WaterExit(transform.position);
		inAir = true;
		//StopPlayer();
	}

	//! The Sealy the player controls. Some old levels also hold a broken leftover copy, so pick the one with the player stats.
	public static PlayerMovement FindMain()
	{
		PlayerMovement fallback = null;
		foreach (PlayerMovement candidate in FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None))
		{
			if (candidate.GetComponent<PlayerManagerScript>() != null)
				return candidate;
			if (fallback == null)
				fallback = candidate;
		}
		return fallback;
	}

	public void drive()
	{
		CheckWater = true;
		rd2d.gravityScale = 0f;
		rd2d.linearVelocity = Vector2.zero;
		isDrive = false;
		StartCoroutine(JColdown());

		inAir = false;
	}
}

[System.Serializable]
public class Vector2Update : UnityEvent<Vector2>
{

}

[System.Serializable]
public class SimpleEvent : UnityEvent
{

}
