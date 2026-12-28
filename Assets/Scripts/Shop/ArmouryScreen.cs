using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The ARMOURY: all seven power-ups, and coins for more uses per level.
/// From the main menu it is only the shop. From the seal screen (Pick) a tap on a card puts that power-up in the chosen slot.
/// </summary>
public class ArmouryScreen : MonoBehaviour
{
    private static ArmouryScreen open;
    private static int closedAt = -1;
    public static bool IsOpen { get { return open != null || Time.frameCount == closedAt; } }

    private static readonly Color Gold = new Color(1f, 0.86f, 0.3f), Soft = new Color(0.85f, 0.95f, 1f), Green = new Color(0.33f, 0.78f, 0.36f);

    private int slot = -1;                  // -1: only the shop
    private Action done;
    private RectTransform content;
    private TextMeshProUGUI coins, toast;
    private float toastTime;

    public static void Open() { Show(-1, null, 60); }

    /// <summary>Choose the power-up for a slot; done runs when the screen closes.</summary>
    public static void Pick(int slot, Action done) { Show(slot, done, 75); }

    private static void Show(int slot, Action done, int order)
    {
        if (open != null) return;
        var canvas = SealyUI.Screen("ArmouryScreen", order);
        open = canvas.gameObject.AddComponent<ArmouryScreen>();
        open.slot = slot;
        open.done = done;
        open.Build();
        GameAudio.Play("ui_open", 0.9f, 0f);
    }

    public static void Close()
    {
        if (open == null) return;
        GameAudio.Play("ui_back", 0.9f, 0f);
        Finish();
    }

    private static void Finish()
    {
        var after = open.done;
        Destroy(open.gameObject);
        open = null;
        closedAt = Time.frameCount;
        if (after != null) after();
    }

    private void OnDestroy() { if (open == this) open = null; }

    private void Build()
    {
        var t = transform;
        var dim = SealyUI.Box(t, "Dim", Vector2.zero, new Vector2(4000f, 4000f), new Color(0.02f, 0.05f, 0.12f, 0.82f));
        dim.raycastTarget = true;
        SealyUI.Panel(t, "Panel", new Vector2(0f, -20f), new Vector2(1020f, 1700f), new Color(0.1f, 0.16f, 0.3f, 0.97f));
        var theme = SealyUITheme.Current;
        if (theme != null && theme.headline != null) SealyUI.Icon(t, theme.headline, new Vector2(20f, 790f), slot >= 0 ? 480f : 440f);
        SealyUI.Label(t, slot >= 0 ? "PICK POWER " + (slot + 1) : "ARMOURY", new Vector2(20f, 800f), slot >= 0 ? 56f : 70f, Gold);
        SealyUI.Button(t, "X", new Vector2(440f, 790f), new Vector2(100f, 100f), new Color(0.95f, 0.35f, 0.35f), Close, 52f);
        SealyUI.Box(t, "CoinPill", new Vector2(-385f, 790f), new Vector2(230f, 84f), new Color(0.05f, 0.12f, 0.3f, 0.6f));
        coins = SealyUI.Label(t, "", new Vector2(-355f, 790f), 42f, Gold, 160f);
        if (theme != null) SealyUI.Icon(t, theme.coin, new Vector2(-475f, 790f), 72f);
        SealyUI.Label(t, slot >= 0 ? "TAP THE ONE YOU WANT TO TAKE" : "TAKE 3 INTO EVERY LEVEL. COINS ADD MORE USES.", new Vector2(0f, 655f), 34f, Color.white, 960f);
        content = SealyUI.Rect(t, "Content", Vector2.zero, new Vector2(1000f, 1600f));
        toast = SealyUI.Label(t, "", new Vector2(0f, -765f), 40f, Color.white);
        toast.alpha = 0f;
        Refresh();
    }

    private void Refresh()
    {
        for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
        const float w = 310f, h = 436f, gap = 14f;
        for (int i = 0; i < PowerUps.All.Count; i++)
        {
            int col = i % 3, row = i / 3;
            if (i == 6) col = 1;   // last card in the middle
            Card(PowerUps.All[i], new Vector2((col - 1) * (w + gap), 398f - row * (h + gap)), new Vector2(w, h));
        }
        coins.text = PlayerSave.Coins.ToString();
    }

    private void Card(PowerUps.Info info, Vector2 at, Vector2 size)
    {
        var kind = info.kind;
        int where = PowerUps.SlotOf(kind);
        bool here = slot >= 0 && where == slot;
        if (here) SealyUI.Box(content, "Frame", at, size + new Vector2(14f, 14f), Gold);
        var box = SealyUI.Box(content, "Card " + kind, at, size, here ? new Color(0.2f, 0.45f, 0.66f, 1f) : new Color(1f, 1f, 1f, 0.12f));
        var card = box.rectTransform;
        if (slot >= 0)
        {
            box.raycastTarget = true;
            var tap = box.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => Take(kind));
        }

        var theme = SealyUITheme.Current;
        var round = SealyUI.Box(card, "IconBack", new Vector2(0f, 128f), new Vector2(140f, 140f), info.colour);
        var roundSprite = theme != null ? theme.ButtonFor(info.colour, true) : null;
        if (roundSprite != null) { round.sprite = roundSprite; round.type = Image.Type.Simple; round.color = Color.white; }
        SealyUI.Icon(round.rectTransform, PowerUps.Icon(kind), new Vector2(0f, 4f), 94f);
        if (where >= 0)
        {
            // Already chosen: which slot it is in.
            var tag = SealyUI.Icon(card, SealyShapes.Circle, new Vector2(112f, 172f), 62f);
            tag.color = Gold;
            var number = SealyUI.Label(tag.transform, (where + 1).ToString(), Vector2.zero, 38f, Color.white, 60f);
            number.name = "Slot";
        }
        SealyUI.Label(card, info.name, new Vector2(0f, 30f), 39f, Color.white, 300f);
        SealyUI.Label(card, info.about.ToUpper(), new Vector2(0f, -14f), 25f, Soft, 290f);

        // One dot for each use per level.
        int uses = PowerUps.Uses(kind);
        for (int i = 0; i < PowerUps.MostUses; i++)
        {
            var dot = SealyUI.Icon(card, SealyShapes.Circle, new Vector2((i - 1) * 40f, -62f), 28f);
            dot.color = i < uses ? Gold : new Color(0.05f, 0.12f, 0.3f, 0.55f);
        }
        SealyUI.Label(card, uses == 1 ? "1 USE PER LEVEL" : uses + " USES PER LEVEL", new Vector2(0f, -98f), 25f, Gold, 290f);

        int price = PowerUps.Price(kind);
        var b = SealyUI.Button(card, price > 0 ? "+1 USE: " + price : "BEST", new Vector2(0f, -164f), new Vector2(272f, 84f), Green, () => Buy(info), 34f);
        b.name = "AddUse " + kind;
        if (price <= 0) SealyUI.SetButton(b, "BEST", Green, false);
    }

    private void Take(PowerUps.Kind kind)
    {
        PowerUps.Choose(slot, kind);
        GameAudio.Play("pickup", 0.9f, 0f);
        SealyHaptics.Tap(0.4f);
        Finish();
    }

    private void Buy(PowerUps.Info info)
    {
        if (PowerUps.BuyUse(info.kind))
        {
            GameAudio.Play("buy", 1f, 0f);
            Toast(info.name + ": " + PowerUps.Uses(info.kind) + " USES PER LEVEL", Gold);
            Refresh();
        }
        else { GameAudio.Play("ui_locked", 0.8f, 0f); Toast("NOT ENOUGH COINS", new Color(1f, 0.5f, 0.5f)); }
    }

    private void Toast(string text, Color colour)
    {
        toast.text = text;
        toast.color = colour;
        toastTime = 2f;
    }

    private void Update()
    {
        if (toastTime > 0f) { toastTime -= Time.unscaledDeltaTime; toast.alpha = Mathf.Clamp01(toastTime * 2f); }
        if (Input.GetKeyDown(KeyCode.Escape)) Close();
    }
}
