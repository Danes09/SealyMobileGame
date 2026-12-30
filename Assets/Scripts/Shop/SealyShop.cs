using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The shop, built in code: tabs for the prize machine (PrizePage.cs), sets, Sealy colours, hats, balls, ball trails, underwater trails, coins (in-app purchases
/// and rewarded ads) and boosts (extra health, longer aim). Opened by ShopScript.OpenShop from the menu's shop button.
/// </summary>
public partial class SealyShop : MonoBehaviour
{
    private enum Tab { Prizes, Sets, Sealy, Hat, Ball, Trail, Swim, Coins, Boost }

    private static SealyShop open;
    private Tab tab = Tab.Sets;
    private RectTransform content;
    private TextMeshProUGUI coins, toast;
    private float toastTime;
    private readonly List<Button> tabButtons = new List<Button>();

    private static readonly Color Blue = new Color(0.25f, 0.62f, 0.95f);
    private static readonly Color Green = new Color(0.33f, 0.78f, 0.36f);
    private static readonly Color Orange = new Color(1f, 0.6f, 0.2f);
    private static readonly Color Purple = new Color(0.6f, 0.42f, 0.95f);
    private static readonly Color Panel = new Color(0.1f, 0.16f, 0.3f, 0.97f);

    public static bool IsOpen { get { return open != null; } }

    public static void Open()
    {
        if (open != null) return;
        SealyIAP.Init();
        var canvas = SealyUI.Screen("SealyShop", 60);
        open = canvas.gameObject.AddComponent<SealyShop>();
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
        SealyUI.Panel(t, "Panel", new Vector2(0f, -20f), new Vector2(1020f, 1700f), Panel);
        var theme = SealyUITheme.Current;
        if (theme != null && theme.headline != null) SealyUI.Icon(t, theme.headline, new Vector2(0f, 790f), 440f);
        SealyUI.Label(t, "SHOP", new Vector2(0f, 800f), 80f, new Color(1f, 0.86f, 0.3f));
        SealyUI.Button(t, "X", new Vector2(440f, 790f), new Vector2(100f, 100f), new Color(0.95f, 0.35f, 0.35f), Close, 52f);

        // Coins sit left of the SHOP flag, clear of it.
        SealyUI.Box(t, "CoinPill", new Vector2(-385f, 790f), new Vector2(230f, 84f), new Color(0.05f, 0.12f, 0.3f, 0.6f));
        coins = SealyUI.Label(t, "", new Vector2(-355f, 790f), 42f, new Color(1f, 0.86f, 0.3f), 160f);
        if (theme != null) SealyUI.Icon(t, theme.coin, new Vector2(-475f, 790f), 72f);

        string[] names = { "PRIZES", "SETS", "SEALY", "HATS", "BALL", "BALL TRAIL", "SWIM TRAIL", "COINS", "BOOST" };
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            tabButtons.Add(SealyUI.Button(t, names[i], i < 5 ? new Vector2(-378f + i * 189f, 655f) : new Vector2(-354f + (i - 5) * 236f, 557f), new Vector2(i < 5 ? 180f : 226f, 90f), Blue, () => Show((Tab)index), 34f));
            tabButtons[i].name = "Tab " + (Tab)i;
        }

        // Scrolling area for the cards.
        var view = SealyUI.Rect(t, "View", new Vector2(0f, -160f), new Vector2(980f, 1320f));
        view.gameObject.AddComponent<RectMask2D>();
        var viewImg = view.gameObject.AddComponent<Image>();
        viewImg.color = Color.clear;
        content = SealyUI.Rect(view, "Content", Vector2.zero, new Vector2(980f, 1320f));
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Elastic;

        toast = SealyUI.Label(t, "", new Vector2(0f, -840f), 44f, Color.white);
        Show(Tab.Prizes);
        Cosmetics.Changed += Refresh;
        PrizeMachine.Changed += Refresh;
    }

    private void OnDestroy() { Cosmetics.Changed -= Refresh; PrizeMachine.Changed -= Refresh; }

    private void Update()
    {
        if (coins != null) coins.text = PlayerSave.Coins.ToString();
        if (toast != null && toastTime > 0f)
        {
            toastTime -= Time.unscaledDeltaTime;
            toast.alpha = Mathf.Clamp01(toastTime * 2f);
        }
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (over != null) CloseOver(); else Close();     // the back button of a phone, one page at a time
    }

    private void Toast(string text, Color colour)
    {
        toast.text = text;
        toast.color = colour;
        toastTime = 2f;
    }

    private void Show(Tab which)
    {
        tab = which;
        content.anchoredPosition = Vector2.zero;
        for (int i = 0; i < tabButtons.Count; i++)
            SealyUI.SetButton(tabButtons[i], tabButtons[i].GetComponentInChildren<TextMeshProUGUI>().text, i == (int)tab ? Orange : Blue);
        Refresh();
    }

    private void Refresh()
    {
        if (content == null) return;
        for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);

        TicketBadge();
        if (tab == Tab.Prizes) { Prizes(); return; }
        if (tab == Tab.Sets) { Sets(); return; }
        float top = 0f;
        var cards = new List<System.Action<Vector2>>();
        if (tab != Tab.Coins && tab != Tab.Boost)
        {
            if (tab == Tab.Hat) { TiltRow(); top = 160f; }
            var kind = (Cosmetics.Kind)System.Enum.Parse(typeof(Cosmetics.Kind), tab.ToString());
            foreach (var item in Cosmetics.All)
                if (item.kind == kind && Cosmetics.Listed(item)) { var it = item; cards.Add(at => ItemCard(it, at)); }
        }
        else if (tab == Tab.Coins)
        {
            cards.Add(AdCoinsCard);
            foreach (var pack in SealyIAP.Packs) if (pack.inShop) { var p = pack; cards.Add(at => PackCard(p, at)); }
        }
        else
        {
            cards.Add(HealthCard);
            cards.Add(AimCard);
        }

        const float w = 310f, h = 400f, gap = 16f;
        int rows = Mathf.CeilToInt(cards.Count / 3f);
        content.sizeDelta = new Vector2(980f, top + rows * (h + gap) + gap);
        for (int i = 0; i < cards.Count; i++)
        {
            int col = i % 3, row = i / 3;
            cards[i](new Vector2(-(w + gap) + col * (w + gap), -top - (gap + h / 2f) - row * (h + gap)));
        }
    }

    private RectTransform Card(Vector2 at, bool highlight)
    {
        var card = SealyUI.Box(content, "Card", at, new Vector2(310f, 400f), highlight ? new Color(1f, 0.86f, 0.3f, 0.35f) : new Color(1f, 1f, 1f, 0.1f));
        card.rectTransform.anchorMin = card.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        card.rectTransform.anchoredPosition = at;
        return card.rectTransform;
    }

    private void ItemCard(Cosmetics.Item item, Vector2 at)
    {
        bool owned = Cosmetics.Owned(item);
        bool equipped = Cosmetics.Equipped(item.kind) == item;
        var card = Card(at, equipped);
        card.name = "Item " + item.id;
        Preview(card, item);
        var set = CosmeticSets.Find(item.set);
        if (set != null) SetTag(card, set);
        SealyUI.Label(card, item.name, new Vector2(0f, -70f), 34f, Color.white, 290f);

        Button b = null;
        b = SealyUI.Button(card, "", new Vector2(0f, -145f), new Vector2(270f, 90f), Green, () => OnItem(item), 34f);
        if (equipped) SealyUI.SetButton(b, "EQUIPPED", Orange, false);
        else if (owned) SealyUI.SetButton(b, "EQUIP", Green);
        else if (item.unlock == Cosmetics.Unlock.Coins) SealyUI.SetButton(b, item.price + " COINS", Blue, true);
        else if (item.unlock == Cosmetics.Unlock.Ads) SealyUI.SetButton(b, "WATCH AD " + Cosmetics.AdsWatched(item) + "/" + item.price, Purple);
        else if (item.unlock == Cosmetics.Unlock.Purchase)
        {
            var pack = SealyIAP.Packs.Find(p => p.id == item.productId);
            SealyUI.SetButton(b, pack.name + " " + SealyIAP.PriceText(pack), Orange);
        }
    }

    private static void SetTag(Transform card, CosmeticSets.Set set)
    {
        var tag = SealyUI.Box(card, "SetTag", new Vector2(0f, 176f), new Vector2(210f, 38f), set.colour);
        SealyUI.Label(tag.transform, set.name + " SET", Vector2.zero, 22f, Color.white, 206f);
    }

    // Hats sit straight, or tilted to the left or the right.
    private void TiltRow()
    {
        var row = Top(SealyUI.Box(content, "Tilt", Vector2.zero, new Vector2(944f, 134f), new Color(0.05f, 0.12f, 0.3f, 0.45f)), 83f);
        var label = SealyUI.Label(row, "HAT ANGLE", new Vector2(-310f, 0f), 38f, Color.white, 300f);
        label.alignment = TextAlignmentOptions.Center;
        string[] names = { "LEFT", "STRAIGHT", "RIGHT" };
        for (int i = 0; i < 3; i++)
        {
            int tilt = i - 1;
            var b = SealyUI.Button(row, names[i], new Vector2(-55f + i * 210f, 0f), new Vector2(200f, 90f), Cosmetics.HatTilt == tilt ? Orange : Blue, () => { GameAudio.Play("ui_click", 0.8f, 0f); Cosmetics.HatTilt = tilt; }, 32f);
            b.name = "Tilt " + tilt;
        }
    }

    // Puts something in the scrolling area, this far under its top.
    private static Transform Top(Image img, float down)
    {
        img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        img.rectTransform.anchoredPosition = new Vector2(0f, -down);
        return img.transform;
    }

    // ------------------------------------------------------------------ sets

    private void Sets()
    {
        const float h = 330f, gap = 16f, head = 112f;
        string active = CosmeticSets.ActiveText();
        var info = Top(SealyUI.Box(content, "Active", Vector2.zero, new Vector2(944f, 92f), new Color(0.05f, 0.12f, 0.3f, 0.45f)), 62f);
        var line = SealyUI.Label(info, active == "" ? "WEAR 2, 4 OR 5 PIECES OF A SET FOR A BONUS" : "YOUR BONUS: " + active, Vector2.zero, 30f, active == "" ? Color.white : new Color(1f, 0.86f, 0.3f), 910f);
        line.rectTransform.sizeDelta = new Vector2(910f, 84f);
        float down = head + gap;
        foreach (var set in CosmeticSets.All)
        {
            if (!CosmeticSets.Listed(set)) continue;
            SetCard(set, down + h / 2f, h);
            down += h + gap;
        }
        content.sizeDelta = new Vector2(980f, down);
    }

    private void SetCard(CosmeticSets.Set set, float down, float h)
    {
        int worn = CosmeticSets.WornPieces(set), owned = CosmeticSets.OwnedPieces(set);
        var card = Top(SealyUI.Box(content, "Set " + set.id, Vector2.zero, new Vector2(944f, h), Color.Lerp(set.colour, new Color(0.08f, 0.14f, 0.3f), 0.35f)), down);
        var title = SealyUI.Label(card, set.name, new Vector2(-215f, 122f), 44f, Color.white, 470f);
        title.alignment = TextAlignmentOptions.Left;

        var pack = set.productId == null ? null : SealyIAP.Packs.Find(p => p.id == set.productId);
        var b = SealyUI.Button(card, "", new Vector2(305f, 118f), new Vector2(300f, 78f), Green, () => OnSet(set, pack), 32f);
        b.name = "Wear " + set.id;
        if (pack != null && owned == 0) SealyUI.SetButton(b, "GET ALL 5: " + SealyIAP.PriceText(pack), Orange);
        else if (owned == 0) SealyUI.SetButton(b, "0 OF 5 OWNED", Blue, false);
        else if (worn == owned) SealyUI.SetButton(b, "WORN: " + worn + " OF 5", Orange, false);
        else SealyUI.SetButton(b, "WEAR " + owned + " OF 5", Green);

        var theme = SealyUITheme.Current;
        for (int i = 0; i < CosmeticSets.Kinds.Length; i++)
        {
            var kind = CosmeticSets.Kinds[i];
            var item = CosmeticSets.Piece(set, kind);
            bool mine = Cosmetics.Owned(item), on = Cosmetics.Equipped(kind) == item;
            var at = new Vector2((i - 2) * 182f, 4f);
            if (on) SealyUI.Box(card, "Frame", at, new Vector2(178f, 138f), new Color(1f, 0.86f, 0.3f));
            var tile = SealyUI.Box(card, "Piece " + item.id, at, new Vector2(166f, 126f), Color.Lerp(set.colour, new Color(0.1f, 0.16f, 0.32f), on ? 0.35f : 0.65f));
            tile.raycastTarget = true;
            var tap = tile.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => { GameAudio.Play("ui_click", 0.8f, 0f); Show((Tab)System.Enum.Parse(typeof(Tab), kind.ToString())); });
            var pic = Preview(tile.rectTransform, item);
            pic.anchoredPosition = Vector2.zero;
            pic.localScale = Vector3.one * 0.58f;
            if (mine) continue;
            pic.gameObject.AddComponent<CanvasGroup>().alpha = 0.55f;
            if (theme != null) SealyUI.Icon(tile.transform, theme.lockIcon, new Vector2(56f, -36f), 48f);
        }

        // What 2, 4 and all 5 pieces give; gold once it counts.
        for (int i = 0; i < CosmeticSets.Steps.Length; i++)
        {
            bool on = worn >= CosmeticSets.Steps[i];
            var bonus = CosmeticSets.At(set, i);
            var chip = SealyUI.Box(card, "Bonus " + CosmeticSets.Steps[i], new Vector2((i - 1) * 306f, -113f), new Vector2(298f, 78f), on ? new Color(0.93f, 0.56f, 0.1f) : new Color(0.04f, 0.09f, 0.22f, 0.6f));
            string pieces = i == 2 ? "ALL 5 PIECES" : CosmeticSets.Steps[i] + " PIECES";
            SealyUI.Label(chip.transform, "<size=80%>" + pieces + "</size>\n" + CosmeticSets.Text(bonus.buff, bonus.amount), Vector2.zero, 26f, on ? Color.white : new Color(0.85f, 0.92f, 1f), 296f);
        }
    }

    private void OnSet(CosmeticSets.Set set, SealyIAP.Pack pack)
    {
        if (CosmeticSets.OwnedPieces(set) == 0) { if (pack != null) BuyPack(pack); return; }
        CosmeticSets.Wear(set);
        GameAudio.Play("pickup", 0.9f, 0f);
    }

    private void OnItem(Cosmetics.Item item)
    {
        if (Cosmetics.Owned(item)) { Cosmetics.Equip(item); GameAudio.Play("pickup", 0.8f, 0f); return; }
        switch (item.unlock)
        {
            case Cosmetics.Unlock.Coins:
                if (PlayerSave.TrySpend(item.price))
                {
                    Cosmetics.Give(item);
                    Cosmetics.Equip(item);
                    GameAudio.Play("buy", 1f, 0f);
                    Toast("UNLOCKED " + item.name + "!", new Color(1f, 0.86f, 0.3f));
                }
                else { GameAudio.Play("ui_locked", 0.8f, 0f); Toast("NOT ENOUGH COINS - GET MORE IN COINS", new Color(1f, 0.5f, 0.5f)); }
                break;
            case Cosmetics.Unlock.Ads:
                SealyAds.ShowRewarded("unlock_" + item.id, () =>
                {
                    Cosmetics.AddAdWatched(item);
                    if (Cosmetics.Owned(item)) { Cosmetics.Equip(item); Toast("UNLOCKED " + item.name + "!", new Color(1f, 0.86f, 0.3f)); GameAudio.Play("unlock", 1f, 0f); }
                    else Toast((item.price - Cosmetics.AdsWatched(item)) + " MORE AD(S) TO UNLOCK", Color.white);
                });
                break;
            case Cosmetics.Unlock.Purchase:
                var pack = SealyIAP.Packs.Find(p => p.id == item.productId);
                if (pack != null) BuyPack(pack);
                break;
        }
    }

    private RectTransform Preview(RectTransform card, Cosmetics.Item item)
    {
        var holder = SealyUI.Rect(card, "Preview", new Vector2(0f, 70f), new Vector2(200f, 200f));
        var img = holder.gameObject.AddComponent<Image>();
        img.raycastTarget = false;
        img.preserveAspect = true;
        switch (item.kind)
        {
            case Cosmetics.Kind.Ball:
                img.sprite = item.pattern == Cosmetics.Pattern.Original ? Cosmetics.BallSprite(new Cosmetics.Item { id = "preview_red", colourA = new Color(0.9f, 0.18f, 0.2f) }, 100f) : Cosmetics.BallSprite(item, 100f);
                holder.sizeDelta = new Vector2(170f, 170f);
                break;
            case Cosmetics.Kind.Trail:
                img.sprite = SealyUI.Round;
                img.type = Image.Type.Sliced;
                holder.sizeDelta = new Vector2(240f, 70f);
                img.color = item.unlock == Cosmetics.Unlock.Free ? new Color(1f, 1f, 1f, 0.15f) : (item.pattern == Cosmetics.Pattern.Rainbow ? new Color(1f, 0.6f, 0.6f) : item.colourB);
                var tip = SealyUI.Box(holder, "Tip", new Vector2(-70f, 0f), new Vector2(100f, 70f), item.pattern == Cosmetics.Pattern.Rainbow ? new Color(0.6f, 0.9f, 1f) : item.colourA);
                var ball = SealyUI.Rect(holder, "Ball", new Vector2(110f, 0f), new Vector2(90f, 90f)).gameObject.AddComponent<Image>();
                ball.sprite = Cosmetics.BallSprite(Cosmetics.Equipped(Cosmetics.Kind.Ball).pattern == Cosmetics.Pattern.Original ? new Cosmetics.Item { id = "preview_red", colourA = new Color(0.9f, 0.18f, 0.2f) } : Cosmetics.Equipped(Cosmetics.Kind.Ball), 100f);
                ball.raycastTarget = false;
                break;
            case Cosmetics.Kind.Sealy:
                img.sprite = SealyPicture();
                img.color = item.pattern == Cosmetics.Pattern.Rainbow ? new Color(1f, 0.8f, 0.95f) : item.colourA;
                if (item.pattern == Cosmetics.Pattern.Rainbow) holder.gameObject.AddComponent<RainbowImage>();
                break;
            case Cosmetics.Kind.Hat:
                // Sealy's head with the hat on, cut off under the chin.
                img.color = Color.clear;
                holder.gameObject.AddComponent<RectMask2D>();
                holder.sizeDelta = new Vector2(270f, 200f);
                var head = SealyUI.Rect(holder, "Sealy", new Vector2(0f, -108f), new Vector2(134f, 195f)).gameObject.AddComponent<Image>();
                head.sprite = Seals.Picture(Seals.Kind.Sealy);
                head.preserveAspect = true;
                head.raycastTarget = false;
                Hats.Wear(head, item);
                break;
            case Cosmetics.Kind.Swim:
                img.color = Color.clear;
                holder.sizeDelta = new Vector2(260f, 150f);
                bool rainbow = item.pattern == Cosmetics.Pattern.Rainbow, many = rainbow || item.pattern == Cosmetics.Pattern.Candy;
                if (item.ribbon)
                {
                    var band = SealyUI.Box(holder, "Ribbon", new Vector2(0f, 0f), new Vector2(230f, 44f), item.colourB);
                    if (rainbow) band.gameObject.AddComponent<RainbowImage>();
                }
                for (int i = 0; i < 6; i++)
                {
                    var bit = SealyUI.Icon(holder, SwimTrail.Picture(item.picture), new Vector2(-105f + i * 42f, (i % 2 == 0 ? 1f : -1f) * (16f + i * 5f)), 38f + i * 7f);
                    bit.color = many ? Color.HSVToRGB(i / 6f, 0.5f, 1f) : Color.Lerp(item.colourB, item.colourA, i / 5f);
                    bit.rectTransform.localRotation = Quaternion.Euler(0f, 0f, item.picture == "coin" ? 0f : i * 40f);
                }
                break;
        }
        return holder;
    }

    private static Sprite sealyPicture;

    private static Sprite SealyPicture()
    {
        if (sealyPicture != null) return sealyPicture;
        var player = PlayerManagerScript.Instance != null ? PlayerManagerScript.Instance : FindFirstObjectByType<PlayerManagerScript>();
        if (player != null)
        {
            var sr = player.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sealyPicture = sr.sprite;
        }
        if (sealyPicture == null)
        {
            var config = Resources.Load<JuiceConfig>("SealyJuiceConfig");
            if (config != null) sealyPicture = config.sealy;
        }
        return sealyPicture;
    }

    private void AdCoinsCard(Vector2 at)
    {
        var card = Card(at, true);
        SealyUI.Label(card, "FREE COINS", new Vector2(0f, 150f), 36f, new Color(1f, 0.86f, 0.3f), 290f);
        var theme = SealyUITheme.Current;
        if (theme != null) SealyUI.Icon(card, theme.adIcon, new Vector2(0f, 55f), 120f);
        SealyUI.Label(card, "+" + SealyAds.CoinsPerAd + " COINS  (" + SealyAds.CoinAdsLeftToday + " LEFT TODAY)", new Vector2(0f, -50f), 24f, Color.white, 290f);
        var b = SealyUI.Button(card, "WATCH AD", new Vector2(0f, -145f), new Vector2(270f, 90f), Purple, () =>
        {
            if (SealyAds.CoinAdsLeftToday <= 0) { Toast("COME BACK TOMORROW!", Color.white); return; }
            SealyAds.ShowRewarded("free_coins", () =>
            {
                SealyAds.CountCoinAd();
                PlayerSave.AddCoins(SealyAds.CoinsPerAd);
                GameAudio.Play("coin", 1f, 0f);
                Toast("+" + SealyAds.CoinsPerAd + " COINS!", new Color(1f, 0.86f, 0.3f));
                Refresh();
            });
        }, 36f);
        if (SealyAds.CoinAdsLeftToday <= 0) SealyUI.SetButton(b, "TOMORROW", Purple, false);
    }

    private void PackCard(SealyIAP.Pack pack, Vector2 at)
    {
        bool golden = !pack.consumable;
        var card = Card(at, golden);
        SealyUI.Label(card, pack.name, new Vector2(0f, 150f), 36f, golden ? new Color(1f, 0.86f, 0.3f) : Color.white, 290f);
        var theme = SealyUITheme.Current;
        Sprite pic = theme == null ? null : golden ? Hats.Picture(Cosmetics.Find(pack.id == SealyIAP.PiratePack ? "hat_pirate" : "hat_crown")) : pack.coins >= 8000 ? theme.coinChest : pack.coins >= 3500 ? theme.coinPile : theme.coinBag;
        if (pic != null) SealyUI.Icon(card, pic, new Vector2(0f, golden ? 40f : 55f), golden ? 260f : 130f);     // a hat's picture has room around it

        string what = golden ? "THE WHOLE SET OF 5" : pack.coins + " COINS";
        SealyUI.Label(card, what, new Vector2(0f, pic != null ? -50f : 10f), golden ? 26f : 40f, golden ? Color.white : new Color(1f, 0.86f, 0.3f), 290f);
        var b = SealyUI.Button(card, SealyIAP.PriceText(pack), new Vector2(0f, -145f), new Vector2(270f, 90f), Green, () => BuyPack(pack), 40f);
        if (golden && SealyIAP.Owns(pack)) SealyUI.SetButton(b, "OWNED", Orange, false);
    }

    private void BuyPack(SealyIAP.Pack pack)
    {
        SealyIAP.Buy(pack, (ok, message) =>
        {
            if (ok) { GameAudio.Play("buy", 1f, 0f); Toast(message, new Color(1f, 0.86f, 0.3f)); }
            else Toast(message, new Color(1f, 0.5f, 0.5f));
            Refresh();
        });
    }

    private void HealthCard(Vector2 at)
    {
        var shop = FindFirstObjectByType<ShopScript>();
        int max = shop != null ? shop.maxHealth : 100, price = shop != null ? shop.healthPrice : 100, per = shop != null ? shop.healthPerPurchase : 5;
        int owned = PlayerSave.HealthUpgrade;
        UpgradeCard(at, "EXTRA\nHEALTH", new Color(1f, 0.45f, 0.45f), "+" + owned + " / +" + max, "", owned >= max ? 0 : price,
            () => PlayerSave.SetHealthUpgrade(Mathf.Min(max, owned + per)), "+" + per + " MAX HEALTH!");
    }

    // The slow-motion aim starts while the ball is farther away. Each step costs more.
    private void AimCard(Vector2 at)
    {
        int owned = Mathf.Min(PlayerSave.AimUpgrade, KickAim.UpgradePrices.Length), max = KickAim.UpgradePrices.Length;
        UpgradeCard(at, "LONGER\nAIM", new Color(1f, 0.84f, 0.25f), owned + " / " + max, "SLOW AIM STARTS SOONER", owned >= max ? 0 : KickAim.UpgradePrices[owned],
            () => PlayerSave.SetAimUpgrade(owned + 1), "LONGER AIM RANGE!");
    }

    // price 0: everything is bought.
    private void UpgradeCard(Vector2 at, string title, Color colour, string have, string about, int price, System.Action give, string thanks)
    {
        var card = Card(at, false);
        SealyUI.Label(card, title, new Vector2(0f, 100f), 50f, colour, 290f);
        SealyUI.Label(card, have, new Vector2(0f, about == "" ? -30f : -10f), 40f, Color.white, 290f);
        if (about != "") SealyUI.Label(card, about, new Vector2(0f, -65f), 24f, new Color(0.85f, 0.95f, 1f), 290f);
        var b = SealyUI.Button(card, price + " COINS", new Vector2(0f, -145f), new Vector2(270f, 90f), Blue, () =>
        {
            if (price <= 0) return;
            if (PlayerSave.TrySpend(price))
            {
                give();
                GameAudio.Play("buy", 1f, 0f);
                Toast(thanks, new Color(1f, 0.86f, 0.3f));
            }
            else { GameAudio.Play("ui_locked", 0.8f, 0f); Toast("NOT ENOUGH COINS", new Color(1f, 0.5f, 0.5f)); }
            Refresh();
        }, 36f);
        if (price <= 0) SealyUI.SetButton(b, "MAX", Orange, false);
    }
}

/// <summary>Cycles an image through the rainbow (shop preview of rainbow items).</summary>
public class RainbowImage : MonoBehaviour
{
    private Image img;
    private void Awake() { img = GetComponent<Image>(); }
    private void Update() { if (img != null) img.color = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.25f, 1f), 0.4f, 1f); }
}
