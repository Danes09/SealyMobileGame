using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopScript : MonoBehaviour
{
    public Slider healthSlider;

    [Tooltip("Most extra health the shop can sell.")]
    public int maxHealth;
    [Tooltip("Coins for one health upgrade.")]
    public int healthPrice = 100;
    [Tooltip("Extra max health per purchase.")]
    public int healthPerPurchase = 5;

    public TextMeshProUGUI cashText;
    [Tooltip("Optional. Shows how much extra health is owned.")]
    public TextMeshProUGUI healthText;
    [Tooltip("Optional. Greyed out when the upgrade is maxed or too expensive.")]
    public Button buyButton;
    [Tooltip("Optional. Shows the price, or MAX.")]
    public TextMeshProUGUI buyButtonLabel;
    [Tooltip("Optional. Coin picture next to the price; hidden when the upgrade is maxed.")]
    public GameObject buyPriceIcon;

    public GameObject shopUI;

    void Start()
    {
        Refresh();
    }

    // The menu's shop button opens the new code-built shop (skins, trails, coins, boosts).
    public void OpenShop()
    {
        if (shopUI != null) shopUI.SetActive(false);
        SealyShop.Open();
    }

    public void CloseShop()
    {
        shopUI.SetActive(false);
    }

    public void BuyHealth()
    {
        buyHealth(healthPrice);
    }

    // Old entry point that takes the price from the button. Kept so existing buttons still work.
    public void buyHealth(int price)
    {
        if (PlayerSave.HealthUpgrade >= maxHealth)
        {
            Debug.Log("Health full");
        }
        else if (PlayerSave.TrySpend(price))
        {
            PlayerSave.SetHealthUpgrade(Mathf.Min(maxHealth, PlayerSave.HealthUpgrade + healthPerPurchase));
            Debug.Log("Health Upgrade");
            GameAudio.Play("buy", 1f, 0f);
        }
        else
        {
            Debug.Log("out of cash");
            GameAudio.Play("ui_locked", 0.8f, 0f);
        }

        Refresh();
    }

    // Redraws the shop from the saved values.
    public void Refresh()
    {
        int owned = PlayerSave.HealthUpgrade;
        bool maxed = owned >= maxHealth;

        // The coin pill next to this text counts by itself (CoinLabel); only plain texts are set here.
        if (cashText != null && cashText.GetComponent<CoinLabel>() == null) cashText.text = PlayerSave.Coins.ToString();

        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = owned;
        }

        if (healthText != null) healthText.text = "+" + owned + " / +" + maxHealth;
        if (buyButtonLabel != null) buyButtonLabel.text = maxed ? "MAX" : healthPrice.ToString();
        if (buyPriceIcon != null) buyPriceIcon.SetActive(!maxed);
        if (buyButton != null) buyButton.interactable = !maxed && PlayerSave.Coins >= healthPrice;
    }
}
