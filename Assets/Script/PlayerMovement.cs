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

	//! Stick's sideways push while in the air, and whether it is pulled down to dive
	private float airInputX;
	private bool diving;
	private float jumpTime;

	//! While the jump is cooling down Sealy is held this far under the surface
	private const float surfaceHoldDepth = 0.65f;
	private Coroutine outWaterRoutine;
	private bool landing;
	private float sunkInAirTime;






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

		currentDirection = Vector2.ClampMagnitude(_direction, 1f);
		RotateToDirection();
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
		if (!Mathf.Approximately(inside.x, transform.position.x)) v.x = 0f;
		if (!Mathf.Approximately(inside.y, transform.position.y)) v.y = 0f;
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
		if (WallColision != null) WallColision.SetActive(true);
		if (JumpColdown != null) JumpColdown.SetActive(false);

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
		StartCoroutine(JColdown());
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
		if (inAir)
		{
			AirMove();
			return;
		}

		this.transform.Translate(currentDirection * movementSpeed * Time.deltaTime, Space.World);
		KeepUnderClosedSurface();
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

	//! In the air the stick steers left and right, and pulling it down dives back into the water faster.
	//! Sealy lands as soon as it falls back to the water surface.
	private void AirMove()
	{
		this.transform.Translate(Vector3.right * airInputX * airSteer * movementSpeed * Time.deltaTime, Space.World);
		rd2d.gravityScale = diving ? diveGravity : airGravity;

		Vector2 velocity = new Vector2(airInputX * airSteer * movementSpeed, rd2d.linearVelocity.y);
		if (velocity.sqrMagnitude > 0.01f)
		{
			float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
			this.transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
		}

		if (!landing && Time.time - jumpTime > 0.15f && rd2d.linearVelocity.y <= 0f
			&& exitwaterBodytrigger != null && this.transform.position.y <= exitwaterBodytrigger.transform.position.y)
		{
			Land();
		}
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
		rd2d.gravityScale = 0f;
		// A short dip under the surface on landing; drive() stops it 0.4 s later.
		rd2d.linearVelocity = Vector2.down * 1.5f;
		if (!steering)
			StopPlayer();
		else
			currentDirection = new Vector2(airInputX, 0f);

		Juice.WaterEnter(transform.position);
		StartCoroutine(InWater());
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
		if (CheckWater == true && collision.CompareTag("WaterSurface"))
		{
			isJumping = true;
			outWaterRoutine = StartCoroutine(OutWater());
		}

		if (CheckWater == false && collision.CompareTag("WaterSurface") && inAir && !landing && rd2d.linearVelocity.y <= 0f)
		{
			Land();
		}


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
