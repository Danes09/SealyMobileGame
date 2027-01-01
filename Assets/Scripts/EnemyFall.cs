using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D.Animation;

/// <summary>
/// A beaten enemy tumbles: it pops up, spins, falls off the screen and fades, instead of just vanishing.
/// Everything that could still hurt or count (colliders, shooting, crate throwing) is switched off first.
/// </summary>
public class EnemyFall : MonoBehaviour
{
    private const float Life = 1.6f;

    private SpriteRenderer[] sprites;
    private Color[] colours;
    private float age;
    private Vector2 velocity;
    private float spin;

    public static void Play(GameObject enemy)
    {
        if (enemy == null || enemy.GetComponent<EnemyFall>() != null) return;

        foreach (Collider2D c in enemy.GetComponentsInChildren<Collider2D>(true)) c.enabled = false;
        foreach (MonoBehaviour b in enemy.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (b != null && !(b is EnemyFall) && !(b is SpriteSkin)) b.enabled = false;      // the bones keep holding the picture
        }
        foreach (var puppet in enemy.GetComponentsInChildren<PenguinPuppet>()) puppet.Beaten();
        foreach (Rigidbody2D body in enemy.GetComponentsInChildren<Rigidbody2D>(true)) body.simulated = false;
        foreach (Animator a in enemy.GetComponentsInChildren<Animator>(true)) a.enabled = false;

        // Health bars go away at once.
        foreach (Transform t in enemy.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("Health_Bar")) t.gameObject.SetActive(false);
        }

        enemy.tag = "Untagged";
        enemy.AddComponent<EnemyFall>();
    }

    private void Start()
    {
        sprites = GetComponentsInChildren<SpriteRenderer>();
        colours = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            colours[i] = sprites[i].color;
            sprites[i].sortingOrder += 50;   // in front of the platform it falls past
        }
        foreach (var g in GetComponentsInChildren<SortingGroup>()) g.sortingOrder += 50;

        float side = transform.position.x > 0f ? 1f : -1f;
        velocity = new Vector2(side * Random.Range(0.8f, 1.6f), Random.Range(3.5f, 4.5f));
        spin = -side * Random.Range(300f, 480f);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        age += dt;

        velocity.y -= 14f * dt;
        transform.position += (Vector3)(velocity * dt);
        transform.Rotate(0f, 0f, spin * dt);

        float fade = Mathf.Clamp01((age - Life * 0.55f) / (Life * 0.45f));
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] == null) continue;
            Color c = colours[i];
            c.a *= 1f - fade;
            sprites[i].color = c;
        }

        if (age >= Life) Destroy(gameObject);
    }
}
