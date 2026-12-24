using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The ARMOURY (main menu): buy charges of power-ups with coins. They are used in levels from the
/// round buttons on the right edge of the screen.
/// </summary>
public class ArmouryScreen : MonoBehaviour
{
    private static ArmouryScreen open;
    private TextMeshProUGUI coins;
    private readonly System.Collections.Generic.List<(PowerUps.Kind kind, TextMeshProUGUI count)> counts = new System.Collections.Generic.List<(PowerUps.Kind, TextMeshProUGUI)>();

    public static void Open()
    {
        if (open != null) return;
        var canvas = SealyUI.Screen("ArmouryScreen", 60);
        open = canvas.gameObject.AddComponent<ArmouryScreen>();
        open.Build();
        GameAudio.Play("ui_open", 0.9f, 0f);
    }

    public static void Close()
    {
        if (open == null) return;
        GameAudio.Play("ui_back", 0.9f, 0f);
        Destroy(open.gameObject);
        open = null;
    }

    private void Build()
    {
        var t = transform;
        var dim = SealyUI.Box(t, "Dim", Vector2.zero, new Vector2(4000f, 4000f), new Color(0.02f, 0.05f, 0.12f, 0.82f));
        dim.raycastTarget = true;
        SealyUI.Panel(t, "Panel", new Vector2(0f, -20f), new Vector2(1020f, 1700f), new Color(0.1f, 0.16f, 0.3f, 0.97f));
        var theme = SealyUITheme.Current;
        if (theme != null && theme.headline != null) SealyUI.Icon(t, theme.headline, new Vector2(0f, 790f), 440f);
        SealyUI.Label(t, "ARMOURY", new Vector2(0f, 800f), 70f, new Color(1f, 0.86f, 0.3f));
        SealyUI.Button(t, "X", new Vector2(440f, 790f), new Vector2(100f, 100f), new Color(0.95f, 0.35f, 0.35f), Close, 52f);
        SealyUI.Box(t, "CoinPill", new Vector2(-385f, 790f), new Vector2(230f, 84f), new Color(0.05f, 0.12f, 0.3f, 0.6f));
        coins = SealyUI.Label(t, "", new Vector2(-355f, 790f), 42f, new Color(1f, 0.86f, 0.3f), 160f);
        if (theme != null) SealyUI.Icon(t, theme.coin, new Vector2(-475f, 790f), 72f);
        SealyUI.Label(t, "POWER-UPS: TAP THEM DURING A LEVEL", new Vector2(0f, 660f), 34f, Color.white, 960f);

        const float w = 310f, h = 420f, gap = 16f;
        for (int i = 0; i < PowerUps.All.Count; i++)
        {
            var info = PowerUps.All[i];
            int col = i % 3, row = i / 3;
            if (i == 6) col = 1;   // last card in the middle
            var at = new Vector2(-(w + gap) + col * (w + gap), 380f - row * (h + gap));
            var card = SealyUI.Box(t, "Card", at, new Vector2(w, h), new Color(1f, 1f, 1f, 0.12f)).rectTransform;
            var round = SealyUI.Box(card, "IconBack", new Vector2(0f, 110f), new Vector2(150f, 150f), info.colour);
            var roundSprite = theme != null ? theme.ButtonFor(info.colour, true) : null;
            if (roundSprite != null) { round.sprite = roundSprite; round.type = Image.Type.Simple; round.color = Color.white; }
            var icon = PowerUps.Icon(info.kind);
            if (icon != null) SealyUI.Icon(round.rectTransform, icon, new Vector2(0f, 4f), 100f);
            SealyUI.Label(card, info.name, new Vector2(0f, 5f), 40f, Color.white, 300f);
            SealyUI.Label(card, info.about.ToUpper(), new Vector2(0f, -45f), 26f, new Color(0.85f, 0.95f, 1f), 290f);
            var have = SealyUI.Label(card, "", new Vector2(0f, -95f), 30f, new Color(1f, 0.86f, 0.3f), 290f);
            counts.Add((info.kind, have));
            var kind = info.kind;
            SealyUI.Button(card, info.price + " COINS", new Vector2(0f, -160f), new Vector2(270f, 86f), new Color(0.33f, 0.78f, 0.36f), () =>
            {
                if (PowerUps.Buy(kind)) { GameAudio.Play("buy", 1f, 0f); Refresh(); }
                else GameAudio.Play("ui_back", 0.9f, 0f);
            }, 36f);
        }
        Refresh();
    }

    private void Refresh()
    {
        if (coins != null) coins.text = PlayerSave.Coins.ToString();
        foreach (var c in counts) c.count.text = "YOU HAVE " + PowerUps.Charges(c.kind);
    }
}
