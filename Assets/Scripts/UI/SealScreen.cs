using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// CHOOSE YOUR SEAL, shown before a level (from the map, SURVIVAL or NEXT LEVEL).
/// A card for each seal at the top, below them what the chosen seal can do with its upgrades (coins), then the
/// three power-ups to take along (tap one to change it), and PLAY.
/// A locked seal shows how to get it: free after a level, or bought now.
/// </summary>
public class SealScreen : MonoBehaviour
{
    private static SealScreen open;
    public static bool IsOpen { get { return open != null || Time.frameCount == closedAt; } }      // also in the frame of the back button
    private static int closedAt = -1;

    private static readonly Color Green = new Color(0.33f, 0.78f, 0.36f), Blue = new Color(0.25f, 0.62f, 0.95f), Orange = new Color(1f, 0.62f, 0.2f);
    private static readonly Color Gold = new Color(1f, 0.86f, 0.3f), Soft = new Color(0.85f, 0.95f, 1f);

    private string scene, title;
    private Seals.Kind shown;
    private Seals.Info fresh;
    private RectTransform content;
    private TextMeshProUGUI coins, toast, level;
    private float toastTime;

    /// <summary>To a level: through this screen. The very first levels start at once while there is only Sealy.</summary>
    public static void StartLevel(int level)
    {
        if (level <= 2 && !Seals.IsUnlocked(Seals.Kind.Secelia)) { Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(level)); }
        else Open(LevelProgress.SceneNameFor(level), "LEVEL " + level + ": " + LevelInfo.TitleOf(level));
    }

    /// <summary>Opens the screen; PLAY loads this scene.</summary>
    public static void Open(string scene, string title)
    {
        if (open != null) return;
        var canvas = SealyUI.Screen("SealScreen", 70);
        open = canvas.gameObject.AddComponent<SealScreen>();
        open.scene = scene;
        open.title = title;
        open.fresh = Seals.NewlyEarned();
        open.shown = open.fresh != null ? open.fresh.kind : Seals.Current;
        Seals.MarkSeen();
        open.Build();
        GameAudio.Play(open.fresh != null ? "unlock" : "ui_open", 0.9f, 0f);
    }

    public static void Close()
    {
        if (open == null) return;
        GameAudio.Play("ui_back", 0.9f, 0f);
        Destroy(open.gameObject);
        open = null;
        closedAt = Time.frameCount;
    }

    private void OnDestroy() { if (open == this) open = null; }

    private void Build()
    {
        var t = transform;
        var dim = SealyUI.Box(t, "Dim", Vector2.zero, new Vector2(4000f, 4000f), new Color(0.02f, 0.05f, 0.12f, 0.82f));
        dim.raycastTarget = true;
        SealyUI.Panel(t, "Panel", new Vector2(0f, -20f), new Vector2(1020f, 1700f), new Color(0.1f, 0.16f, 0.3f, 0.97f));
        var theme = SealyUITheme.Current;
        if (theme != null && theme.headline != null) SealyUI.Icon(t, theme.headline, new Vector2(20f, 790f), 480f);
        SealyUI.Label(t, fresh != null ? "NEW SEAL!" : "CHOOSE SEAL", new Vector2(20f, 800f), 58f, Gold);
        SealyUI.Button(t, "X", new Vector2(440f, 790f), new Vector2(100f, 100f), new Color(0.95f, 0.35f, 0.35f), Close, 52f);
        SealyUI.Box(t, "CoinPill", new Vector2(-385f, 790f), new Vector2(230f, 84f), new Color(0.05f, 0.12f, 0.3f, 0.6f));
        coins = SealyUI.Label(t, "", new Vector2(-355f, 790f), 42f, Gold, 160f);
        if (theme != null) SealyUI.Icon(t, theme.coin, new Vector2(-475f, 790f), 72f);
        content = SealyUI.Rect(t, "Content", Vector2.zero, new Vector2(1000f, 1600f));
        toast = SealyUI.Label(t, "", new Vector2(0f, -640f), 40f, Color.white);     // in the place of the level's name
        toast.alpha = 0f;
        Refresh();
    }

    private void Show(Seals.Kind k)
    {
        if (shown == k) return;
        shown = k;
        GameAudio.Play("ui_click", 0.8f, 0f);
        if (Seals.IsUnlocked(k)) Seals.Choose(k);
        Refresh();
    }

    private void Refresh()
    {
        for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
        for (int i = 0; i < Seals.All.Count; i++) Card(Seals.All[i], new Vector2((i - (Seals.All.Count - 1) * 0.5f) * 318f, 490f));

        var info = Seals.Find(shown);
        bool mine = Seals.IsUnlocked(shown);
        if (info.abilities.Length == 0) AllRounder();
        else
        {
            float y = 105f;
            foreach (var a in info.abilities) { Row(Seals.Find(a), y, mine); y -= 226f; }
        }

        Powers();
        string bonus = CosmeticSets.ActiveText();
        level = SealyUI.Label(content, bonus == "" ? title : title + "\n<size=65%><color=#FFDB4D>SET BONUS: " + bonus + "</color></size>", new Vector2(0f, -640f), 36f, Color.white, 980f);
        if (mine)
        {
            var play = SealyUI.Button(content, "PLAY", new Vector2(0f, -745f), new Vector2(520f, 140f), Green, Play, 64f);
            play.name = "SealPlay";
        }
        else
        {
            var pack = SealyIAP.Packs.Find(p => p.id == info.productId);
            var buy = SealyUI.Button(content, "GET " + info.name + " NOW: " + SealyIAP.PriceText(pack), new Vector2(0f, -745f), new Vector2(640f, 130f), Orange, () => Buy(pack), 44f);
            buy.name = "SealBuy";
        }
        coins.text = PlayerSave.Coins.ToString();
    }

    private void Card(Seals.Info info, Vector2 at)
    {
        bool on = shown == info.kind, mine = Seals.IsUnlocked(info.kind);
        if (on) SealyUI.Box(content, "Frame", at, new Vector2(320f, 474f), Gold);
        var card = SealyUI.Box(content, "Card " + info.kind, at, new Vector2(302f, 456f), on ? Color.Lerp(info.colour, new Color(0.1f, 0.16f, 0.3f), 0.45f) : new Color(0.2f, 0.27f, 0.42f, 1f));
        card.raycastTarget = true;
        var tap = card.gameObject.AddComponent<Button>();
        tap.transition = Selectable.Transition.None;
        var kind = info.kind;
        tap.onClick.AddListener(() => Show(kind));

        var pic = SealyUI.Icon(card.transform, Seals.Picture(info.kind), new Vector2(0f, 62f), 204f);
        pic.color = Cosmetics.ColourNow(Cosmetics.Equipped(Cosmetics.Kind.Sealy));
        if (mine) Hats.Wear(pic, Cosmetics.Equipped(Cosmetics.Kind.Hat));
        if (!mine) pic.color = new Color(0.35f, 0.38f, 0.5f);
        else if (on) { var b = pic.gameObject.AddComponent<UIBob>(); b.height = 8f; b.tilt = 3f; b.speed = 2f; }
        SealyUI.Label(card.transform, info.name, new Vector2(0f, -68f), 48f, Color.white, 290f);
        SealyUI.Label(card.transform, mine ? info.style : "FREE AFTER LEVEL " + info.freeAfterLevel, new Vector2(0f, -114f), 26f, mine ? Soft : Gold, 296f);
        SealyUI.Label(card.transform, info.passive, new Vector2(0f, -170f), 24f, mine ? Gold : Soft, 270f);
        var theme = SealyUITheme.Current;
        if (!mine && theme != null) SealyUI.Icon(card.transform, theme.lockIcon, new Vector2(0f, 62f), 104f);
        if (fresh == info) SealyUI.Label(card.transform, "NEW!", new Vector2(-98f, 200f), 32f, Gold, 110f);
    }

    private void AllRounder()
    {
        var box = SealyUI.Box(content, "About", new Vector2(0f, 80f), new Vector2(930f, 270f), new Color(1f, 1f, 1f, 0.12f)).transform;
        SealyUI.Icon(box, PowerUps.Icon(PowerUps.Kind.AimBall), new Vector2(-365f, 10f), 140f);
        Left(SealyUI.Label(box, "LONGER SLOW-MOTION AIM", new Vector2(90f, 70f), 40f, Color.white, 700f));
        Left(SealyUI.Label(box, "Ball close in the air? Sealy gets 2.2 seconds to aim it, other seals 1.6.", new Vector2(90f, -25f), 32f, Soft, 700f));
        SealyUI.Label(content, "Good at everything, and easy to play.", new Vector2(0f, -120f), 34f, Soft, 900f);
    }

    // The three power-ups to take along. Tap one to put another in its place.
    private void Powers()
    {
        var box = SealyUI.Box(content, "Powers", new Vector2(0f, -533f), new Vector2(950f, 146f), new Color(0.05f, 0.12f, 0.3f, 0.45f)).transform;
        Left(SealyUI.Label(box, "POWER-UPS", new Vector2(-265f, 20f), 38f, Color.white, 360f));
        Left(SealyUI.Label(box, "TAP TO CHANGE", new Vector2(-265f, -25f), 27f, Soft, 360f));
        for (int i = 0; i < PowerUps.Slots; i++)
        {
            int slot = i;
            var info = PowerUps.Find(PowerUps.Slot(i));
            var b = SealyUI.Button(box, "", new Vector2(65f + i * 158f, 0f), new Vector2(126f, 126f), info.colour, () => ArmouryScreen.Pick(slot, Refresh), 30f, true);
            b.name = "PowerSlot " + i;
            SealyUI.Icon(b.transform, PowerUps.Icon(info.kind), new Vector2(0f, 4f), 80f);
            var badge = SealyUI.Box(b.transform, "Uses", new Vector2(44f, -42f), new Vector2(62f, 46f), new Color(0.05f, 0.1f, 0.25f, 0.95f));
            SealyUI.Label(badge.transform, "x" + PowerUps.LevelUses(slot), Vector2.zero, 28f, Color.white, 66f);
        }
    }

    private static void Left(TextMeshProUGUI t) { t.alignment = TextAlignmentOptions.Left; }

    private void Row(Seals.AbilityInfo info, float y, bool mine)
    {
        var box = SealyUI.Box(content, "Ability " + info.ability, new Vector2(0f, y), new Vector2(950f, 214f), new Color(1f, 1f, 1f, 0.12f)).transform;
        var round = SealyUI.Icon(box, SealyShapes.Circle, new Vector2(-408f, 46f), 104f);
        round.color = info.colour;
        SealyUI.Icon(box, Seals.Icon(info.ability), new Vector2(-408f, 48f), 88f);
        Left(SealyUI.Label(box, info.name, new Vector2(60f, 72f), 38f, Color.white, 800f));
        Left(SealyUI.Label(box, info.about, new Vector2(60f, 27f), 29f, Soft, 800f));

        int n = info.upgrades.Length;
        for (int i = 0; i < n; i++)
        {
            var u = info.upgrades[i];
            var a = info.ability;
            int price = Seals.Price(a, u.track);
            string now = string.Format(System.Globalization.CultureInfo.InvariantCulture, u.now, Seals.Value(a, u.track));
            string text = now + "\n<size=80%>" + (price > 0 ? u.more + " FOR " + price : "BEST") + "</size>";
            var b = SealyUI.Button(box, text, new Vector2((i - (n - 1) * 0.5f) * 308f, -52f), new Vector2(296f, 92f), Blue, () => Upgrade(a, u), 31f);
            b.name = "Upgrade " + a + " " + u.track;
            if (price <= 0) SealyUI.SetButton(b, text, Green, false);
            else if (!mine) SealyUI.SetButton(b, text, Blue, false);
        }
    }

    private void Upgrade(Seals.Ability a, Seals.Upgrade u)
    {
        if (Seals.Buy(a, u.track))
        {
            GameAudio.Play("buy", 1f, 0f);
            Toast(Seals.Find(a).name + ": " + string.Format(System.Globalization.CultureInfo.InvariantCulture, u.now, Seals.Value(a, u.track)), Gold);
            Refresh();
        }
        else { GameAudio.Play("ui_locked", 0.8f, 0f); Toast("NOT ENOUGH COINS", new Color(1f, 0.5f, 0.5f)); }
    }

    private void Buy(SealyIAP.Pack pack)
    {
        SealyIAP.Buy(pack, (ok, message) =>
        {
            if (this == null) return;
            if (ok) { GameAudio.Play("unlock", 1f, 0f); Seals.Choose(shown); Seals.MarkSeen(); }
            Refresh();
            Toast(message, ok ? Gold : new Color(1f, 0.5f, 0.5f));
        });
    }

    private void Play()
    {
        Seals.Choose(shown);
        open = null;
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }

    private void Toast(string text, Color colour)
    {
        toast.text = text;
        toast.color = colour;
        toastTime = 2f;
        toast.transform.SetAsLastSibling();
    }

    private void Update()
    {
        if (toastTime > 0f) { toastTime -= Time.unscaledDeltaTime; toast.alpha = Mathf.Clamp01(toastTime * 2f); }
        if (level != null) level.alpha = toastTime > 0f ? 1f - toast.alpha : 1f;
        if (Input.GetKeyDown(KeyCode.Escape) && !ArmouryScreen.IsOpen) Close();
    }
}
