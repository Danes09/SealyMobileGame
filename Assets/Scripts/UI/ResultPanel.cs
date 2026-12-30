using TMPro;
using UnityEngine;

/// <summary>
/// The win and game-over panels. When shown, counts the points and the coins earned up from zero.
/// Also shows the prize tickets of a first win, and adds the rewarded-ad button: CONTINUE on game over, 2X COINS on a win (each once per try).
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
        ShowTickets();
        ShowAdButton();
    }

    // ---------------------------------------------------------------- prize tickets, for the first win of a level

    private const float TicketSpace = 120f;
    private GameObject ticketRow;

    private void ShowTickets()
    {
        int n = GameManagerScript.Instance != null ? GameManagerScript.Instance.TicketsWon : 0;
        if (n == 0 || ticketRow != null || coinsText == null) return;
        var coinRow = (RectTransform)coinsText.transform.parent;
        var card = (RectTransform)coinRow.parent;
        Grow(card, TicketSpace);
        var row = SealyUI.Rect(card, "TicketRow", new Vector2(0f, coinRow.anchoredPosition.y - coinRow.rect.height * 0.5f - 60f), new Vector2(520f, 100f));
        SealyUI.Icon(row, Resources.Load<Sprite>("Prizes/ticket"), new Vector2(-155f, 0f), 120f);
        SealyUI.Label(row, "+" + n + (n == 1 ? " TICKET" : " TICKETS"), new Vector2(55f, 0f), 54f, new Color(1f, 0.86f, 0.3f), 360f);
        ticketRow = row.gameObject;
    }

    // ---------------------------------------------------------------- watch an ad for a reward

    private const float AdSpace = 160f;   // the card grows by this to make room for the button
    private GameObject adButton;

    private void ShowAdButton()
    {
        HideAdButton();
        var game = GameManagerScript.Instance;
        var ui = GameUIManagerScript.Instance;
        if (game == null || ui == null || coinsText == null) return;
        bool lost = ui.gameOverPanel != null && transform.IsChildOf(ui.gameOverPanel.transform);
        if (lost ? !game.CanContinue : !game.CanDoubleCoins) return;

        var coinRow = (RectTransform)coinsText.transform.parent;
        var card = (RectTransform)coinRow.parent;
        Grow(card, AdSpace);
        // Win: between the coins and NEXT LEVEL. Game over: between the coins and TRY AGAIN.
        float y = coinRow.anchoredPosition.y - coinRow.rect.height * 0.5f - 22f - 70f - (ticketRow != null ? TicketSpace : 0f);
        var b = SealyUI.Button(card, lost ? "WATCH AD: CONTINUE" : "WATCH AD: 2X COINS", new Vector2(0f, y),
            new Vector2(620f, 140f), new Color(0.6f, 0.42f, 0.95f), () => Watch(lost), 50f);
        adButton = b.gameObject;
        adButton.name = lost ? "AdContinue" : "AdDouble";
    }

    private void HideAdButton()
    {
        if (adButton == null) return;
        Grow((RectTransform)adButton.transform.parent, -AdSpace);
        adButton.SetActive(false);
        Destroy(adButton);
        adButton = null;
    }

    // Makes the card taller; what hangs from its middle moves with the top half.
    private static void Grow(RectTransform card, float by)
    {
        card.sizeDelta += new Vector2(0f, by);
        foreach (RectTransform child in card)
        {
            if (!Mathf.Approximately(child.anchorMin.y, 0.5f) || !Mathf.Approximately(child.anchorMax.y, 0.5f)) continue;
            var move = new Vector2(0f, by * 0.5f);
            var bob = child.GetComponent<UIBob>();
            if (bob != null) bob.Shift(move);
            else child.anchoredPosition += move;
        }
    }

    private void Watch(bool lost)
    {
        SealyAds.ShowRewarded(lost ? "continue" : "double_coins", () =>
        {
            var game = GameManagerScript.Instance;
            if (game == null) return;
            if (lost) { HideAdButton(); game.ContinueAfterAd(); return; }
            coins = game.DoubleCoinsAfterAd();
            HideAdButton();
            // Count up again, to the doubled number.
            time = delay;
            done = false;
            GameAudio.Play("unlock", 1f, 0f);
        });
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
