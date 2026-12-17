using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Drops coloured paper pieces down the screen each time its panel is shown. Used behind the win card.
/// Runs on real time because the game is paused when a level is won.
/// </summary>
public class UIConfetti : MonoBehaviour
{
    public Sprite sprite;
    public int count = 46;

    private static readonly Color[] Colours =
    {
        new Color(1f, 0.84f, 0.25f), new Color(1f, 0.42f, 0.38f), new Color(0.50f, 0.90f, 0.45f),
        new Color(0.42f, 0.75f, 1f), Color.white,
    };

    private RectTransform[] pieces;
    private Vector2[] velocity;
    private float[] spin;
    private float[] sway;
    private float bottom;

    private void OnEnable()
    {
        var area = (RectTransform)transform;
        float width = Mathf.Max(area.rect.width, 600f);
        float height = Mathf.Max(area.rect.height, 1000f);
        bottom = -height * 0.5f - 60f;

        if (pieces == null) Build();

        for (int i = 0; i < pieces.Length; i++)
        {
            pieces[i].gameObject.SetActive(true);
            pieces[i].anchoredPosition = new Vector2(Random.Range(-width * 0.5f, width * 0.5f), height * 0.5f + Random.Range(40f, 900f));
            pieces[i].localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            velocity[i] = new Vector2(Random.Range(-70f, 70f), -Random.Range(520f, 900f));
            spin[i] = Random.Range(-360f, 360f);
            sway[i] = Random.Range(0f, 6f);
        }
    }

    private void Build()
    {
        pieces = new RectTransform[count];
        velocity = new Vector2[count];
        spin = new float[count];
        sway = new float[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Piece", typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = Colours[i % Colours.Length];
            image.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            float size = Random.Range(22f, 40f);
            rect.sizeDelta = new Vector2(size, size * 0.62f);
            pieces[i] = rect;
        }
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float time = Time.unscaledTime;
        for (int i = 0; i < pieces.Length; i++)
        {
            RectTransform piece = pieces[i];
            if (!piece.gameObject.activeSelf) continue;

            Vector2 p = piece.anchoredPosition;
            p += velocity[i] * dt;
            p.x += Mathf.Sin(time * 3f + sway[i]) * 90f * dt;
            piece.anchoredPosition = p;
            piece.Rotate(0f, 0f, spin[i] * dt);

            if (p.y < bottom) piece.gameObject.SetActive(false);
        }
    }
}
