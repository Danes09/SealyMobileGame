using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The in-game HUD: health and energy bars, points, food count and the pause button.
/// It only reads PlayerManagerScript; the buttons call GameManagerScript.
/// Lives in the SealyHUD prefab, which every level's LevelCanvas holds.
/// </summary>
public class GameHud : MonoBehaviour
{
    public static GameHud Instance;

    [Header("Health")]
    public RectTransform healthFill;
    [Tooltip("Pale bar behind the health bar that catches up slowly, to show how much was just lost.")]
    public RectTransform healthGhost;
    public Image healthFillImage;
    public TMP_Text healthText;
    public RectTransform healthIcon;

    [Header("Energy")]
    public RectTransform energyFill;

    [Header("Points")]
    public TMP_Text pointsText;
    public RectTransform pointsPill;

    [Header("Food (shown after the first food pickup)")]
    public GameObject foodPill;
    public TMP_Text foodText;

    [Header("Effects")]
    [Tooltip("Red edge of the screen. Flashes on damage and pulses at low health.")]
    public Image damageVignette;

    private static readonly Color Healthy = new Color(0.40f, 0.84f, 0.38f);
    private static readonly Color Warning = new Color(1f, 0.78f, 0.22f);
    private static readonly Color Danger = new Color(0.96f, 0.36f, 0.33f);

    private float maxHealth = 1f;
    private float maxEnergy = 1f;
    private float shownHealth = 1f;   // 0..1, what the bar draws
    private float ghostHealth = 1f;
    private float shownEnergy = 1f;
    private float shownPoints;
    private int drawnPoints = -1;
    private int drawnHealth = -1;
    private int drawnFood = -1;
    private int startFood;
    private float pointsPunch;
    private float iconPunch;
    private float flash;
    private bool started;

    private void Awake()
    {
        Instance = this;
        if (foodPill != null) foodPill.SetActive(false);
        if (damageVignette != null) SetVignette(0f);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ------------------------------------------------------------------ buttons

    public void Pause()
    {
        if (GameManagerScript.Instance != null && Time.timeScale > 0f) GameManagerScript.Instance.PauseToggle();
    }

    public void Resume()
    {
        if (GameManagerScript.Instance != null) GameManagerScript.Instance.PauseToggle();
    }

    public void Restart()
    {
        if (GameManagerScript.Instance != null) GameManagerScript.Instance.RestartGame();
    }

    public void MainMenu()
    {
        if (GameManagerScript.Instance != null) GameManagerScript.Instance.ReturnToMainMenu();
    }

    public void NextLevel()
    {
        if (GameManagerScript.Instance != null) GameManagerScript.Instance.LoadNextLevel();
    }

    // ------------------------------------------------------------------ effects

    /// <summary>Flashes the red screen edge and bumps the heart. Called when Sealy is hurt.</summary>
    public void DamageFlash()
    {
        flash = 1f;
        iconPunch = 1f;
    }

    // ------------------------------------------------------------------ drawing

    private void Update()
    {
        PlayerManagerScript player = PlayerManagerScript.Instance;
        if (player == null) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        // The real maximums. (Remembering the highest value seen went wrong: a heal at full health is over the top for
        // one frame, and the bar then looked less than full for the rest of the level.)
        maxHealth = Mathf.Max(1f, player.MaxHealth);
        maxEnergy = Mathf.Max(1f, player.MaxEnergy);

        float health = Mathf.Clamp01(player.playerHealth / maxHealth);
        float energy = Mathf.Clamp01(player.playerEnergy / maxEnergy);

        if (!started)
        {
            started = true;
            shownHealth = ghostHealth = health;
            shownEnergy = energy;
            shownPoints = player.playerTotalPoints;
            startFood = (int)player.playerHunger;
        }

        shownHealth = Mathf.MoveTowards(shownHealth, health, dt * 2.5f);
        ghostHealth = ghostHealth < shownHealth ? shownHealth : Mathf.MoveTowards(ghostHealth, shownHealth, dt * 0.35f);
        shownEnergy = Mathf.MoveTowards(shownEnergy, energy, dt * 1.5f);

        SetFill(healthFill, shownHealth);
        SetFill(healthGhost, ghostHealth);
        SetFill(energyFill, shownEnergy);

        if (healthFillImage != null)
        {
            healthFillImage.color = health > 0.5f ? Color.Lerp(Warning, Healthy, (health - 0.5f) * 2f)
                                                  : Color.Lerp(Danger, Warning, health * 2f);
        }

        int healthNumber = Mathf.CeilToInt(Mathf.Min(player.playerHealth, maxHealth));
        if (healthText != null && healthNumber != drawnHealth)
        {
            drawnHealth = healthNumber;
            healthText.text = healthNumber.ToString();
        }

        DrawPoints(player.playerTotalPoints, dt);
        DrawFood((int)player.playerHunger);
        DrawWarnings(health, dt);
    }

    private static void SetFill(RectTransform fill, float amount)
    {
        if (fill == null) return;
        bool visible = amount > 0.001f;
        if (fill.gameObject.activeSelf != visible) fill.gameObject.SetActive(visible);
        if (!visible) return;
        // Never thinner than the rounded ends, or the sprite would be crushed.
        fill.anchorMax = new Vector2(Mathf.Max(amount, 0.07f), 1f);
    }

    private void DrawPoints(float points, float dt)
    {
        if (points > shownPoints + 0.5f && pointsPunch < 0.3f) pointsPunch = 1f;
        float step = Mathf.Max(40f, Mathf.Abs(points - shownPoints) * 8f) * dt;
        shownPoints = Mathf.MoveTowards(shownPoints, points, step);

        int number = Mathf.RoundToInt(shownPoints);
        if (pointsText != null && number != drawnPoints)
        {
            drawnPoints = number;
            pointsText.text = number.ToString();
        }

        if (pointsPill != null)
        {
            pointsPunch = Mathf.Max(0f, pointsPunch - dt / 0.25f);
            pointsPill.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(pointsPunch * Mathf.PI));
        }
    }

    private void DrawFood(int food)
    {
        if (foodPill == null || food == drawnFood) return;
        drawnFood = food;
        // Hunger starts at a fixed value and only changes when Sealy eats, so the pill stays away until then.
        if (food != startFood && !foodPill.activeSelf) foodPill.SetActive(true);
        if (foodText != null) foodText.text = food.ToString();
    }

    private void DrawWarnings(float health, float dt)
    {
        bool low = health > 0f && health <= 0.25f;
        float beat = low ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f) : 0f;

        iconPunch = Mathf.Max(0f, iconPunch - dt / 0.3f);
        if (healthIcon != null)
        {
            healthIcon.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(iconPunch * Mathf.PI) + 0.12f * beat);
        }

        flash = Mathf.Max(0f, flash - dt / 0.45f);
        if (damageVignette != null) SetVignette(Mathf.Max(flash * 0.75f, low ? 0.18f + 0.14f * beat : 0f));
    }

    private void SetVignette(float alpha)
    {
        Color colour = damageVignette.color;
        colour.a = alpha;
        damageVignette.color = colour;
        bool visible = alpha > 0.003f;
        if (damageVignette.enabled != visible) damageVignette.enabled = visible;
    }
}
