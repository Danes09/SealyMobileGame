using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The shop's PRIZES page: the machine, its chances, where tickets come from, and the prize coming out.</summary>
public partial class SealyShop
{
    private static readonly Color Gold = new Color(1f, 0.86f, 0.3f), Dark = new Color(0.05f, 0.12f, 0.3f, 0.45f);
    private static Sprite Art(string name) { return Resources.Load<Sprite>("Prizes/" + name); }

    // Things on the page are placed from its top, like the cards.
    private static T Down<T>(T part, float x, float down) where T : Component
    {
        var rt = (RectTransform)part.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(x, -down);
        return part;
    }

    private void Prizes()
    {
        int tickets = PrizeMachine.Tickets, sure = PrizeMachine.SureIn;
        Down(SealyUI.Icon(content, Art("machine"), Vector2.zero, 530f), -270f, 285f).name = "Machine";

        var pill = Down(SealyUI.Box(content, "Tickets", Vector2.zero, new Vector2(460f, 110f), Dark), 210f, 85f);
        SealyUI.Icon(pill.transform, Art("ticket"), new Vector2(-150f, 0f), 120f);
        SealyUI.Label(pill.transform, tickets + (tickets == 1 ? " TICKET" : " TICKETS"), new Vector2(55f, 0f), 46f, Gold, 320f);

        var box = Down(SealyUI.Box(content, "Sure", Vector2.zero, new Vector2(460f, 170f), Dark), 210f, 240f);
        SealyUI.Label(box.transform, sure == 0 ? "YOU HAVE EVERY SET PIECE!" : sure == 1 ? "THE NEXT PRIZE IS A NEW SET PIECE!" : "A NEW SET PIECE IN " + sure + " PRIZES OR SOONER", new Vector2(0f, 26f), 32f, Color.white, 430f);
        const float bar = 400f;
        float full = sure == 0 ? 1f : (PrizeMachine.SureEvery - sure + 1f) / PrizeMachine.SureEvery;
        SealyUI.Box(box.transform, "Bar", new Vector2(0f, -50f), new Vector2(bar, 30f), new Color(0f, 0f, 0f, 0.45f));
        SealyUI.Box(box.transform, "Fill", new Vector2(-bar * (1f - full) * 0.5f, -50f), new Vector2(bar * full, 30f), Gold);

        var open = Down(SealyUI.Button(content, "OPEN A PRIZE", Vector2.zero, new Vector2(460f, 140f), Green, OpenPrize, 48f), 210f, 420f);
        open.name = "OpenPrize";
        if (tickets == 0) SealyUI.SetButton(open, "NO TICKETS", Green, false);

        // The chances stand right under the button, before anything is opened or bought.
        for (int i = 0; i < PrizeMachine.Tiers.Length; i++)
        {
            var t = PrizeMachine.Tiers[i];
            var chip = Down(SealyUI.Box(content, "Chance " + t, Vector2.zero, new Vector2(226f, 112f), PrizeMachine.ColourOf(t)), -354f + i * 236f, 625f);
            SealyUI.Label(chip.transform, "<size=62%>" + t.ToString().ToUpper() + "</size>\n" + Percent(PrizeMachine.TierChance(t)), Vector2.zero, 44f, Color.white, 220f);
        }
        Down(SealyUI.Button(content, "ALL PRIZES AND CHANCES", Vector2.zero, new Vector2(934f, 90f), Blue, Chances, 36f), 0f, 745f).name = "AllChances";

        Down(SealyUI.Label(content, "GET TICKETS", Vector2.zero, 44f, Gold), 0f, 840f);
        const float row = 1090f;
        TicketCard(-326f, row, "DAILY GIFT", "+1 TICKET\nEVERY DAY", Art("ticket"), PrizeMachine.GiftReady ? "TAKE IT" : "TOMORROW", Green, PrizeMachine.GiftReady, "TakeGift", () => { if (PrizeMachine.TakeGift()) GotTickets(1); });
        TicketCard(0f, row, "WATCH AD", "+1 TICKET\nONCE A DAY", SealyUITheme.Current != null ? SealyUITheme.Current.adIcon : null, PrizeMachine.AdReady ? "WATCH AD" : "TOMORROW", Purple, PrizeMachine.AdReady, "TicketAd",
            () => SealyAds.ShowRewarded("ticket", () => { if (PrizeMachine.AdWatched()) GotTickets(1); }));
        TicketCard(326f, row, "WIN LEVELS", "FIRST WIN +" + PrizeMachine.PerLevel + "\nBOSS LEVEL +" + PrizeMachine.PerBoss, SealyUITheme.Current != null ? SealyUITheme.Current.star : null, null, Green, false, "", null);
        float end = row + 215f;

        if (PrizeMachine.Selling)
        {
            var packs = SealyIAP.Packs.Where(p => p.tickets > 0).ToList();
            for (int i = 0; i < packs.Count; i++)
            {
                var p = packs[i];
                TicketCard((i - (packs.Count - 1) * 0.5f) * 326f, row + 416f, p.name, "+" + p.tickets + " TICKETS", Art("ticket"), SealyIAP.PriceText(p), Orange, true, "Buy " + p.tickets, () => BuyPack(p));
            }
            end += 416f;
        }
        Down(SealyUI.Label(content, "EVERY PRIZE IS ALSO SOLD IN THE SHOP PAGES", Vector2.zero, 28f, new Color(0.85f, 0.95f, 1f)), 0f, end + 30f);
        content.sizeDelta = new Vector2(980f, end + 80f);
    }

    private void TicketCard(float x, float down, string title, string about, Sprite picture, string button, Color colour, bool on, string name, System.Action press)
    {
        var card = Card(new Vector2(x, -down), false);
        SealyUI.Label(card, title, new Vector2(0f, 155f), 36f, Gold, 290f);
        SealyUI.Icon(card, picture, new Vector2(0f, 62f), 124f);
        SealyUI.Label(card, about, new Vector2(0f, button == null ? -90f : -50f), 30f, Color.white, 290f);
        if (button == null) return;
        var b = SealyUI.Button(card, button, new Vector2(0f, -145f), new Vector2(270f, 90f), colour, press, 36f);
        b.name = name;
        if (!on) SealyUI.SetButton(b, button, colour, false);
    }

    private void GotTickets(int n)
    {
        GameAudio.Play("unlock", 1f, 0f);
        Toast("+" + n + (n == 1 ? " TICKET!" : " TICKETS!"), Gold);
    }

    /// <summary>0.6 is 60%, 0.0233 is 2.33%.</summary>
    private static string Percent(float chance) { return (chance * 100f).ToString(chance >= 0.0995f ? "0.#" : "0.##", System.Globalization.CultureInfo.InvariantCulture) + "%"; }

    // A round red number on the PRIZES tab while there are tickets.
    private void TicketBadge()
    {
        var tab = tabButtons[(int)Tab.Prizes].transform;
        var old = tab.Find("Badge");
        if (old != null) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
        if (PrizeMachine.Tickets == 0) return;
        var badge = SealyUI.Box(tab, "Badge", new Vector2(72f, 38f), new Vector2(54f, 50f), new Color(0.95f, 0.25f, 0.3f));
        SealyUI.Label(badge.transform, Mathf.Min(99, PrizeMachine.Tickets).ToString(), Vector2.zero, 30f, Color.white, 54f);
    }

    // ------------------------------------------------------------------ a page over the shop

    private GameObject over;

    private Transform Over(string name)
    {
        CloseOver();
        var back = SealyUI.Box(transform, name, Vector2.zero, new Vector2(4000f, 4000f), new Color(0.05f, 0.09f, 0.2f, 0.97f));
        back.raycastTarget = true;
        over = back.gameObject;
        return back.transform;
    }

    private void CloseOver()
    {
        if (over == null) return;
        over.SetActive(false);
        Destroy(over);
        over = null;
    }

    // ------------------------------------------------------------------ all prizes and their chances

    private void Chances()
    {
        GameAudio.Play("ui_open", 0.8f, 0f);
        var t = Over("Chances");
        SealyUI.Panel(t, "Panel", new Vector2(0f, -20f), new Vector2(1020f, 1700f), Panel);
        SealyUI.Label(t, "PRIZES AND CHANCES", new Vector2(-40f, 745f), 54f, Gold, 800f);
        SealyUI.Button(t, "X", new Vector2(420f, 750f), new Vector2(100f, 100f), new Color(0.95f, 0.35f, 0.35f), () => { GameAudio.Play("ui_back", 0.8f, 0f); CloseOver(); }, 52f).name = "CloseChances";
        SealyUI.Label(t, "PRIZES OF THE SAME COLOUR ALL HAVE THE SAME CHANCE. AFTER " + (PrizeMachine.SureEvery - 1) + " PRIZES WITHOUT A NEW SET PIECE THE NEXT ONE IS A NEW SET PIECE, BY THESE CHANCES AMONG THE PIECES YOU DON'T HAVE. A PRIZE YOU HAVE ALREADY TURNS INTO COINS.",
            new Vector2(0f, 615f), 27f, Color.white, 900f);

        var view = SealyUI.Rect(t, "ChanceView", new Vector2(0f, -145f), new Vector2(980f, 1340f));
        view.gameObject.AddComponent<RectMask2D>();
        view.gameObject.AddComponent<Image>().color = Color.clear;
        var list = SealyUI.Rect(view, "List", Vector2.zero, new Vector2(980f, 100f));
        list.anchorMin = list.anchorMax = list.pivot = new Vector2(0.5f, 1f);
        list.anchoredPosition = Vector2.zero;
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.content = list; scroll.horizontal = false;

        var pool = PrizeMachine.Pool();
        float down = 10f;
        foreach (var tier in PrizeMachine.Tiers)
        {
            var items = pool.Where(i => PrizeMachine.TierOf(i) == tier).ToList();
            var head = Down(SealyUI.Box(list, "Head " + tier, Vector2.zero, new Vector2(944f, 74f), PrizeMachine.ColourOf(tier)), 0f, down + 37f);
            SealyUI.Label(head.transform, tier.ToString().ToUpper() + "  " + Percent(PrizeMachine.TierChance(tier)) + "   <size=70%>ONE YOU HAVE: +" + PrizeMachine.DoubleCoins(tier) + " COINS</size>", Vector2.zero, 38f, Color.white, 930f);
            down += 86f;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                bool mine = Cosmetics.Owned(item);
                var tile = Down(SealyUI.Box(list, "Prize " + item.id, Vector2.zero, new Vector2(226f, 226f), mine ? new Color(1f, 0.86f, 0.3f, 0.35f) : new Color(1f, 1f, 1f, 0.1f)), -354f + i % 4 * 236f, down + 113f + i / 4 * 236f);
                var pic = Preview(tile.rectTransform, item);
                pic.anchoredPosition = new Vector2(0f, 32f);
                pic.localScale = Vector3.one * 0.68f;
                string kind = item.kind == Cosmetics.Kind.Trail ? "BALL TRAIL" : item.kind == Cosmetics.Kind.Swim ? "SWIM TRAIL" : item.kind.ToString().ToUpper();
                SealyUI.Label(tile.transform, item.name + "\n<size=80%>" + kind + "  " + Percent(PrizeMachine.Chance(item, pool)) + "</size>", new Vector2(0f, -76f), 24f, Color.white, 222f);
                if (mine) SealyUI.Label(tile.transform, "YOURS", new Vector2(0f, 98f), 22f, Gold, 200f);
            }
            down += Mathf.CeilToInt(items.Count / 4f) * 236f + 14f;
        }
        list.sizeDelta = new Vector2(980f, down);
    }

    // ------------------------------------------------------------------ the prize comes out

    private bool skip;

    private void OpenPrize()
    {
        var prize = PrizeMachine.Open();       // given and saved before the show starts
        if (prize == null) { GameAudio.Play("ui_locked", 0.8f, 0f); Toast("NO TICKETS", new Color(1f, 0.5f, 0.5f)); return; }
        StopAllCoroutines();
        StartCoroutine(ShowPrize(prize));
    }

    private IEnumerator ShowPrize(PrizeMachine.Prize prize)
    {
        var t = Over("PrizeShow");
        skip = false;
        var tap = over.AddComponent<Button>();
        tap.transition = Selectable.Transition.None;
        tap.onClick.AddListener(() => skip = true);
        var colour = PrizeMachine.ColourOf(prize.tier);

        var machine = SealyUI.Icon(t, Art("machine"), new Vector2(0f, 120f), 900f).rectTransform;
        GameAudio.Play("impact_crate", 0.6f, 0f);
        for (float s = 0f; s < 0.8f && !skip; s += Time.unscaledDeltaTime)
        {
            float k = Mathf.Sin(s / 0.8f * Mathf.PI);
            machine.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(s * 46f) * 3.5f * k);
            machine.localScale = new Vector3(1f + 0.03f * k, 1f - 0.03f * k, 1f);
            yield return null;
        }
        machine.localRotation = Quaternion.identity;
        machine.localScale = Vector3.one;

        // Out of the slot, then up to the middle while it grows.
        var ball = SealyUI.Icon(t, Art("capsule_" + prize.tier.ToString().ToLower()), Vector2.zero, 420f).rectTransform;
        Vector2 slot = new Vector2(30f, -210f), low = new Vector2(60f, -520f), middle = new Vector2(0f, 140f);
        GameAudio.Play("ball_bounce", 0.9f, 0f);
        for (float s = 0f; s < 0.75f && !skip; s += Time.unscaledDeltaTime)
        {
            float k = s / 0.75f, a = Mathf.Clamp01(k / 0.35f), b = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.35f) / 0.65f));
            ball.anchoredPosition = k < 0.35f ? Vector2.Lerp(slot, low, a * a) : Vector2.Lerp(low, middle, b);
            ball.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, k);
            ball.localRotation = Quaternion.Euler(0f, 0f, k * 360f);
            machine.localScale = Vector3.one * (1f - 0.25f * b);
            machine.GetComponent<Image>().color = Color.Lerp(Color.white, new Color(0.35f, 0.4f, 0.55f, 0.35f), b);
            yield return null;
        }
        ball.anchoredPosition = middle;
        ball.localRotation = Quaternion.identity;
        for (float s = 0f; s < 0.5f && !skip; s += Time.unscaledDeltaTime)
        {
            ball.localScale = Vector3.one * (1f + 0.1f * s / 0.5f + 0.05f * Mathf.Sin(s * 40f));
            ball.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(s * 52f) * 9f);
            yield return null;
        }
        machine.gameObject.SetActive(false);
        ball.gameObject.SetActive(false);

        // Open.
        GameAudio.Play("unlock", 1f, 0f);
        SealyHaptics.Buzz(0.12f, 0.8f);
        var rays = SealyUI.Icon(t, Art("rays"), middle, 1500f);
        rays.name = "Rays";
        rays.color = new Color(colour.r, colour.g, colour.b, 0.38f);
        var card = SealyUI.Box(t, "PrizeCard", middle, new Vector2(620f, 660f), Color.Lerp(colour, new Color(0.08f, 0.14f, 0.3f), 0.45f));
        var top = SealyUI.Box(card.transform, "Tier", new Vector2(0f, 330f), new Vector2(380f, 84f), colour);
        SealyUI.Label(top.transform, prize.tier.ToString().ToUpper(), Vector2.zero, 48f, Color.white, 370f);
        var pic = Preview(card.rectTransform, prize.item);
        pic.anchoredPosition = new Vector2(0f, 70f);
        pic.localScale = Vector3.one * 1.75f;
        SealyUI.Label(card.transform, prize.item.name, new Vector2(0f, -165f), 60f, Color.white, 590f);
        var set = CosmeticSets.Find(prize.item.set);
        if (set != null)
        {
            var tag = SealyUI.Box(card.transform, "SetTag", new Vector2(0f, -232f), new Vector2(420f, 52f), set.colour);
            SealyUI.Label(tag.transform, set.name + " SET: " + CosmeticSets.OwnedPieces(set) + " OF 5", Vector2.zero, 30f, Color.white, 410f);
        }
        SealyUI.Label(card.transform, prize.isNew ? "NEW!" : "YOU HAVE IT: +" + prize.coins + " COINS", new Vector2(0f, -288f), 42f, Gold, 590f).name = "What";

        // One button to wear it, one to go on.
        bool again = PrizeMachine.Tickets > 0;
        if (prize.isNew)
            SealyUI.Button(t, "WEAR IT", new Vector2(0f, -340f), new Vector2(520f, 130f), Green, () => { Cosmetics.Equip(prize.item); GameAudio.Play("pickup", 0.9f, 0f); CloseOver(); }, 50f).name = "WearPrize";
        if (again) SealyUI.Button(t, "OPEN ANOTHER (" + PrizeMachine.Tickets + ")", new Vector2(0f, -495f), new Vector2(520f, 130f), Orange, OpenPrize, 46f).name = "OpenAnother";
        SealyUI.Button(t, "OK", new Vector2(0f, again ? -650f : -495f), new Vector2(520f, 130f), Blue, () => { GameAudio.Play("ui_back", 0.8f, 0f); CloseOver(); }, 50f).name = "PrizeOk";

        for (float s = 0f; card != null && rays != null; s += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(s / 0.28f), pop = k < 1f ? Mathf.Sin(k * Mathf.PI * 0.62f) / Mathf.Sin(Mathf.PI * 0.62f) : 1f;
            card.transform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, pop);
            rays.transform.localRotation = Quaternion.Euler(0f, 0f, s * 22f);
            yield return null;
        }
    }
}
