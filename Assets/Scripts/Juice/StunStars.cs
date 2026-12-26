using UnityEngine;

/// <summary>
/// Keeps the dizzy stars over Sealy's head while Sealy moves, then lets them fade once Sealy can move again.
/// It follows instead of being a child of Sealy, so the stars stay upright when Sealy turns or gets squashed.
/// Added by Juice.PlayerStunned.
/// </summary>
public class StunStars : MonoBehaviour
{
    private const float ShortestShow = 0.8f;

    public PlayerMovement player;
    private float age;
    private bool ending;

    private void LateUpdate()
    {
        if (player == null) { Destroy(gameObject); return; }
        Vector3 at = player.transform.position + Vector3.up * 0.6f;
        transform.position = new Vector3(at.x, at.y, transform.position.z);

        age += Time.deltaTime;
        if (ending || age < ShortestShow || player.Stunned) return;
        ending = true;
        foreach (var ps in GetComponentsInChildren<ParticleSystem>(true)) ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
    }
}
