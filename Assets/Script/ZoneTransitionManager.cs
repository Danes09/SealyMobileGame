using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ZoneTransitionManager : MonoBehaviour
{
	public SimpleEvent ZoneTransitionStarted;
	public GameObject player;
	public GameObject playerball;
	public GameObject levelBounds;
	public GameObject waterBody;
	public GameObject waterSurface;
	public float waterFillTime;
	public float waterFillYOffset = 4f;
	public float playerSwimOffset = 3f;
	public Transform playerSwimToRef;
	public Camera mainCam;
	public float cameraTransitionTime;
	public float cameraHeight;
	private BouncingBall bouncingBall;
	private PlayerMovement playerMovement;
	private Rigidbody2D ballRb2d;

	[ContextMenu("TransitionNextZone")]
	public void ExecuteZoneTransition()
	{
		StartCoroutine(DoTransitionSequence());
	}

	public void ExecuteZoneTransition(System.Action transitionCompleteAction)
	{
		StartCoroutine(DoTransitionSequence(transitionCompleteAction));
	}

	// One floor change at a time: points earned during a change used to start a second one on top,
	// which could leave the ball frozen in the air.
	private bool busy;

	private IEnumerator DoTransitionSequence(System.Action transitionCompleteAction = null)
    {
		while (busy) yield return null;
		busy = true;

        ZoneTransitionStarted?.Invoke();
		TapReceiver.gameInputBlocked = true;
		playerMovement.StopPlayer();
        yield return StartCoroutine(DisableBallRoutine());
        yield return StartCoroutine(FillScreen());
        yield return StartCoroutine(SetPlayerLocation());
        StartCoroutine(RepositionPlayerBallWater());
        yield return StartCoroutine(MoveCameraAndBounds());

        bouncingBall.enabled = true;
		ballRb2d.bodyType = RigidbodyType2D.Dynamic;
		playerMovement.enabled = true;
		playerMovement.AfterTransition();
		TapReceiver.gameInputBlocked = false;
        
        busy = false;
        transitionCompleteAction?.Invoke();
	}

	IEnumerator DisableBallRoutine()
	{
		bouncingBall.Reset();

		// Wait for the ball to settle, but never forever: a ball resting on a cage or bouncing between walls used to block the level.
		float waited = 0f;
		while (ballRb2d.linearVelocity != Vector2.zero && waited < 1.5f)
		{
			waited += Time.deltaTime;
			yield return null;
		}
		ballRb2d.linearVelocity = Vector2.zero;

		bouncingBall.enabled = false;
		ballRb2d.bodyType = RigidbodyType2D.Static;
	}

	IEnumerator FillScreen()
	{
		float moved = 0f;
		while (moved < waterFillYOffset)
		{
			float step = Mathf.Min(waterFillYOffset / waterFillTime * Time.deltaTime, waterFillYOffset - moved);
			Vector3 up = Vector3.up * step;
			waterBody.transform.Translate(up, Space.World);
			waterSurface.transform.Translate(up, Space.World);
			bouncingBall.transform.Translate(up, Space.World);
			moved += step;
			yield return null;
		}
	}

	//! Glide Sealy to the spot under the water where the move up starts. This used to "swim" Sealy there with a timer that
	//! assumed the old swim speed and a Sealy that was not stunned or in the air; when either was off, Sealy ended up
	//! below the floor after the move and dropped out of the level.
	IEnumerator SetPlayerLocation()
	{
		playerMovement.ResetForTransition();
		Vector3 start = player.transform.position;
		Vector3 target = new Vector3(playerSwimToRef.position.x, playerSwimToRef.position.y, start.z);
		float duration = Mathf.Clamp(Vector3.Distance(start, target) / 4f, 0.35f, 1.5f);
		for (float t = 0f; t < 1f; )
		{
			t = Mathf.Min(1f, t + Time.deltaTime / duration);
			player.transform.position = Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t));
			yield return null;
		}
		playerMovement.StopPlayer();
		playerMovement.enabled = false;
	}

	IEnumerator OldSetPlayerLocation()
	{
		Vector3 targetPos = new Vector2(playerSwimToRef.position.x, player.transform.position.y);
		Vector3 startPos = player.transform.position;
		//float alpha = 0;
		
		playerMovement.SetPlayerMoveDirection(targetPos);

		float expectedTimeTaken = Vector3.Magnitude(targetPos - startPos) / 3;

		// while (player.transform.position.x != 0)
		// {
		// 	alpha = 1 - (Mathf.Clamp(Vector3.SqrMagnitude((targetPos - player.transform.position)/Vector3.SqrMagnitude(targetPos - startPos)), 0, 1) * Time.deltaTime * 5);
		// 	player.transform.position = Vector3.Lerp(startPos, targetPos, alpha);
		// 	yield return null;
		// }
		yield return new WaitForSeconds(expectedTimeTaken);

		targetPos = new Vector3(player.transform.position.x, playerSwimToRef.position.y);
		startPos = player.transform.position;

		playerMovement.SetPlayerMoveDirection(targetPos);

		expectedTimeTaken = Vector3.Magnitude(targetPos - startPos) / 3;

		// while (player.transform.position.y != targetPos.y)
		// {
		// 	alpha = 1 - (Mathf.Clamp(Vector3.SqrMagnitude((targetPos - player.transform.position) / Vector3.SqrMagnitude(targetPos - startPos)), 0, 1) * Time.deltaTime * 5);
		// 	player.transform.position = Vector3.Lerp(startPos, targetPos, alpha);
		// 	yield return null;
		// }
		yield return new WaitForSeconds(expectedTimeTaken);
		
		playerMovement.StopPlayer();
		playerMovement.enabled = false;
	}

	//! Moves everything up by exactly cameraHeight. The old loop waited until the camera was within 0.05 of its goal,
	//! but one slow frame could step right past that window and the camera (with Sealy, the ball and the walls)
	//! then kept flying up forever. It also moved Sealy in Sealy's own tilted direction, so a tilted Sealy slid sideways.
	IEnumerator MoveCameraAndBounds()
	{
		float moved = 0f;
		while (moved < cameraHeight)
		{
			float step = Mathf.Min(cameraHeight / cameraTransitionTime * Time.deltaTime, cameraHeight - moved);
			Vector3 up = Vector3.up * step;
			mainCam.transform.Translate(up, Space.World);
			levelBounds.transform.Translate(up, Space.World);
			player.transform.Translate(up, Space.World);
			playerball.transform.Translate(up, Space.World);
			moved += step;
			yield return null;
		}
	}

	IEnumerator RepositionPlayerBallWater()
	{
		float moved = 0f;
		while (moved < waterFillYOffset)
		{
			float step = Mathf.Min(waterFillYOffset / waterFillTime * Time.deltaTime, waterFillYOffset - moved);
			Vector3 down = Vector3.down * step;
			waterBody.transform.Translate(down, Space.World);
			waterSurface.transform.Translate(down, Space.World);
			bouncingBall.transform.Translate(down, Space.World);
			player.transform.Translate(down, Space.World);
			moved += step;
			yield return null;
		}
	}

	private void Start()
	{
		// The block is a static flag: a level left during a move-up must not start the next level blocked.
		TapReceiver.gameInputBlocked = false;
		bouncingBall = playerball.GetComponent<BouncingBall>();
		playerMovement = player.GetComponent<PlayerMovement>();
		ballRb2d = playerball.GetComponent<Rigidbody2D>();
		mainCam = Camera.main;
	}
}

/*
 * 1. Wait for ball to stop bouncing and turn off ball physics
 * 2. Move water and ball upwards until water fills the screen
 * 3. Move player character horizontally to the center of the screen and then upwards
 * 4. Move camera and level bounds upwards and move player character, water, and ball 
 		downwards to the original y level
 * 5. Enable ball physics, activate next area
 */
