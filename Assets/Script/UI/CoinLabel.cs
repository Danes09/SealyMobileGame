using TMPro;
using UnityEngine;

/// <summary>
/// Shows the saved coin total and counts up or down when it changes.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class CoinLabel : MonoBehaviour
{
    private TMP_Text label;
    private float shown;
    private int drawn = -1;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        shown = PlayerSave.Coins;
        Draw();
    }

    private void Update()
    {
        int target = PlayerSave.Coins;
        if (Mathf.Approximately(shown, target)) return;
        float step = Mathf.Max(60f, Mathf.Abs(target - shown) * 6f) * Time.unscaledDeltaTime;
        shown = Mathf.MoveTowards(shown, target, step);
        Draw();
    }

    private void Draw()
    {
        int value = Mathf.RoundToInt(shown);
        if (value == drawn) return;
        drawn = value;
        label.text = value.ToString();
    }
}
