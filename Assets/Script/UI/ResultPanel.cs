using TMPro;
using UnityEngine;

/// <summary>
/// The win and game-over panels. When shown, counts the points and the coins earned up from zero.
/// </summary>
public class ResultPanel : MonoBehaviour
{
    public TMP_Text pointsText;
    public TMP_Text coinsText;
    [Tooltip("Bumps each time the coin number ticks.")]
    public RectTransform coinIcon;
    [Tooltip("Seconds to wait before counting starts, so the panel's pop-in finishes first.")]
    public float delay = 0.35f;
    public float countTime = 0.9f;

    private int points;
    private int coins;
    private float time;
    private int lastDrawnCoins = -1;
    private float coinPunch;
    private bool done;

    private void OnEnable()
    {
        points = PlayerManagerScript.Instance != null ? (int)PlayerManagerScript.Instance.playerTotalPoints : 0;
        coins = GameManagerScript.Instance != null ? GameManagerScript.Instance.BankCoins() : 0;
        time = 0f;
        done = false;
        lastDrawnCoins = -1;
        Draw(0f);
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        if (coinIcon != null)
        {
            coinPunch = Mathf.Max(0f, coinPunch - dt / 0.12f);
            coinIcon.localScale = Vector3.one * (1f + 0.2f * coinPunch);
        }

        if (done) return;
        time += dt;
        float t = Mathf.Clamp01((time - delay) / countTime);
        Draw(t);
        if (t >= 1f)
        {
            done = true;
            if (coins > 0) GameAudio.Play("coin", 0.9f, 0f);
        }
    }

    private void Draw(float t)
    {
        float eased = 1f - (1f - t) * (1f - t);
        int shownPoints = Mathf.RoundToInt(points * eased);
        int shownCoins = Mathf.RoundToInt(coins * eased);

        if (pointsText != null) pointsText.text = shownPoints.ToString();
        if (coinsText != null) coinsText.text = "+" + shownCoins;

        if (shownCoins != lastDrawnCoins)
        {
            if (lastDrawnCoins >= 0)
            {
                GameAudio.Play("coin_tick", 0.6f, 0.1f);
                coinPunch = 1f;
            }
            lastDrawnCoins = shownCoins;
        }
    }
}
