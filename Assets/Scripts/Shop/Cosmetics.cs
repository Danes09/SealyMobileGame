using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Everything the shop sells that changes how the game looks: ball skins, ball trails and Sealy colours.
/// Owned and equipped items are saved in PlayerPrefs.
/// </summary>
public static class Cosmetics
{
    public enum Kind { Ball, Trail, Sealy }
    public enum Pattern { Plain, Original, Stripes, Melon, Galaxy, Rainbow, Gold, Candy }

    /// <summary>How an item is unlocked.</summary>
    public enum Unlock { Free, Coins, Ads, Purchase }

    [Serializable]
    public class Item
    {
        public string id;
        public Kind kind;
        public string name;
        public Unlock unlock;
        public int price;          // coins, or number of ads to watch
        public string productId;   // in-app purchase that also unlocks it (Purchase items)
        public Color colourA = Color.white;
        public Color colourB = Color.white;
        public Pattern pattern;
        public string season;      // "xmas": only sold during that event (kept forever once owned)
        public bool hat;           // Sealy items: wears a Christmas hat in hatColour
        public Color hatColour = Color.red;
    }

    public static readonly List<Item> All = new List<Item>
    {
        // Christmas event (Dec 1 - Jan 6). Listed first while the event is on.
        new Item { id = "ball_candycane", kind = Kind.Ball, name = "CANDY CANE", unlock = Unlock.Coins, price = 600, colourA = Hex("E63946"), colourB = Color.white, pattern = Pattern.Candy, season = "xmas" },
        new Item { id = "ball_bauble", kind = Kind.Ball, name = "BAUBLE", unlock = Unlock.Ads, price = 2, colourA = Hex("C1121F"), colourB = Hex("FFD166"), pattern = Pattern.Gold, season = "xmas" },
        new Item { id = "trail_snow", kind = Kind.Trail, name = "SNOWFALL", unlock = Unlock.Coins, price = 700, colourA = Color.white, colourB = Hex("BFE8FF"), pattern = Pattern.Galaxy, season = "xmas" },
        new Item { id = "trail_tinsel", kind = Kind.Trail, name = "TINSEL", unlock = Unlock.Ads, price = 2, colourA = Hex("FF4D4D"), colourB = Hex("2DC653"), season = "xmas" },
        new Item { id = "sealy_santa", kind = Kind.Sealy, name = "SANTA SEALY", unlock = Unlock.Free, colourA = Color.white, hat = true, hatColour = Hex("E5383B"), season = "xmas" },
        new Item { id = "sealy_elf", kind = Kind.Sealy, name = "ELF SEALY", unlock = Unlock.Coins, price = 800, colourA = Hex("D8F5D0"), hat = true, hatColour = Hex("2DC653"), season = "xmas" },

        // Ball skins
        new Item { id = "ball_classic", kind = Kind.Ball, name = "CLASSIC", unlock = Unlock.Free, pattern = Pattern.Original },
        new Item { id = "ball_ocean", kind = Kind.Ball, name = "OCEAN", unlock = Unlock.Coins, price = 300, colourA = Hex("3FA9F5") },
        new Item { id = "ball_lime", kind = Kind.Ball, name = "LIME", unlock = Unlock.Coins, price = 300, colourA = Hex("7ED957") },
        new Item { id = "ball_sunny", kind = Kind.Ball, name = "SUNNY", unlock = Unlock.Coins, price = 400, colourA = Hex("FFD23F") },
        new Item { id = "ball_bubblegum", kind = Kind.Ball, name = "BUBBLEGUM", unlock = Unlock.Ads, price = 2, colourA = Hex("FF8CC6") },
        new Item { id = "ball_grape", kind = Kind.Ball, name = "GRAPE", unlock = Unlock.Coins, price = 500, colourA = Hex("9B6BFF") },
        new Item { id = "ball_beach", kind = Kind.Ball, name = "BEACH BALL", unlock = Unlock.Coins, price = 900, colourA = Hex("FF5A5A"), colourB = Hex("3FA9F5"), pattern = Pattern.Stripes },
        new Item { id = "ball_melon", kind = Kind.Ball, name = "WATERMELON", unlock = Unlock.Ads, price = 3, colourA = Hex("4CB944"), colourB = Hex("1F7A2E"), pattern = Pattern.Melon },
        new Item { id = "ball_galaxy", kind = Kind.Ball, name = "GALAXY", unlock = Unlock.Coins, price = 1500, colourA = Hex("2B1B5A"), colourB = Hex("8F6BFF"), pattern = Pattern.Galaxy },
        new Item { id = "ball_rainbow", kind = Kind.Ball, name = "RAINBOW", unlock = Unlock.Coins, price = 2000, pattern = Pattern.Rainbow },
        new Item { id = "ball_gold", kind = Kind.Ball, name = "GOLDEN", unlock = Unlock.Purchase, productId = SealyIAP.GoldenPack, colourA = Hex("FFC83D"), colourB = Hex("FFF1A8"), pattern = Pattern.Gold },

        // Ball trails
        new Item { id = "trail_none", kind = Kind.Trail, name = "NONE", unlock = Unlock.Free },
        new Item { id = "trail_cloud", kind = Kind.Trail, name = "CLOUD", unlock = Unlock.Coins, price = 400, colourA = new Color(1f, 1f, 1f, 0.8f), colourB = new Color(1f, 1f, 1f, 0f) },
        new Item { id = "trail_fire", kind = Kind.Trail, name = "FIRE", unlock = Unlock.Coins, price = 800, colourA = Hex("FFE066"), colourB = Hex("FF3B1F") },
        new Item { id = "trail_ice", kind = Kind.Trail, name = "ICE", unlock = Unlock.Ads, price = 2, colourA = Hex("E8FBFF"), colourB = Hex("5CC8FF") },
        new Item { id = "trail_bubbles", kind = Kind.Trail, name = "BUBBLES", unlock = Unlock.Coins, price = 1000, colourA = Hex("BFF4FF"), colourB = Hex("6FD3FF"), pattern = Pattern.Galaxy },
        new Item { id = "trail_stars", kind = Kind.Trail, name = "STARS", unlock = Unlock.Ads, price = 3, colourA = Hex("FFF1A8"), colourB = Hex("FFC83D"), pattern = Pattern.Gold },
        new Item { id = "trail_rainbow", kind = Kind.Trail, name = "RAINBOW", unlock = Unlock.Coins, price = 2500, pattern = Pattern.Rainbow },
        new Item { id = "trail_gold", kind = Kind.Trail, name = "GOLD DUST", unlock = Unlock.Purchase, productId = SealyIAP.GoldenPack, colourA = Hex("FFF1A8"), colourB = Hex("FFB000"), pattern = Pattern.Gold },

        // Sealy colours
        new Item { id = "sealy_classic", kind = Kind.Sealy, name = "CLASSIC", unlock = Unlock.Free, colourA = Color.white },
        new Item { id = "sealy_pink", kind = Kind.Sealy, name = "STRAWBERRY", unlock = Unlock.Coins, price = 500, colourA = Hex("FFC2DA") },
        new Item { id = "sealy_mint", kind = Kind.Sealy, name = "MINT", unlock = Unlock.Coins, price = 500, colourA = Hex("B8F5D8") },
        new Item { id = "sealy_sky", kind = Kind.Sealy, name = "SKY", unlock = Unlock.Ads, price = 2, colourA = Hex("B9DFFF") },
        new Item { id = "sealy_lemon", kind = Kind.Sealy, name = "LEMON", unlock = Unlock.Coins, price = 700, colourA = Hex("FFF0A0") },
        new Item { id = "sealy_lavender", kind = Kind.Sealy, name = "LAVENDER", unlock = Unlock.Coins, price = 900, colourA = Hex("D8C4FF") },
        new Item { id = "sealy_choco", kind = Kind.Sealy, name = "CHOCO", unlock = Unlock.Ads, price = 3, colourA = Hex("C08A64") },
        new Item { id = "sealy_shadow", kind = Kind.Sealy, name = "SHADOW", unlock = Unlock.Coins, price = 1800, colourA = Hex("6B6F85") },
        new Item { id = "sealy_rainbow", kind = Kind.Sealy, name = "RAINBOW", unlock = Unlock.Coins, price = 3000, pattern = Pattern.Rainbow, colourA = Color.white },
        new Item { id = "sealy_gold", kind = Kind.Sealy, name = "GOLDEN", unlock = Unlock.Purchase, productId = SealyIAP.GoldenPack, colourA = Hex("FFD86A"), pattern = Pattern.Gold },
    };

    public static event Action Changed;

    public static Item Find(string id) { return All.Find(i => i.id == id); }

    public static bool Owned(Item item)
    {
        if (PlayerPrefs.GetInt("sealy.own." + item.id, 0) == 1) return true;
        // A free event gift is only free while its event is on (SeasonEvent gives it for keeps).
        return item.unlock == Unlock.Free && (item.season == null || SeasonEvent.Active(item.season));
    }

    /// <summary>Event items show in the shop only during their event, or once owned.</summary>
    public static bool Listed(Item item)
    {
        return item.season == null || SeasonEvent.Active(item.season) || Owned(item);
    }

    public static void Give(Item item)
    {
        PlayerPrefs.SetInt("sealy.own." + item.id, 1);
        PlayerPrefs.Save();
        if (Changed != null) Changed();
    }

    /// <summary>Ads watched so far toward an Ads item.</summary>
    public static int AdsWatched(Item item) { return PlayerPrefs.GetInt("sealy.ads." + item.id, 0); }

    public static void AddAdWatched(Item item)
    {
        int n = AdsWatched(item) + 1;
        PlayerPrefs.SetInt("sealy.ads." + item.id, n);
        if (n >= item.price) Give(item);
        else { PlayerPrefs.Save(); if (Changed != null) Changed(); }
    }

    public static Item Equipped(Kind kind)
    {
        string id = PlayerPrefs.GetString("sealy.equip." + kind, "");
        Item item = Find(id);
        if (item == null || item.kind != kind || !Owned(item)) item = All.Find(i => i.kind == kind && i.unlock == Unlock.Free && i.season == null);
        return item;
    }

    public static void Equip(Item item)
    {
        if (!Owned(item)) return;
        PlayerPrefs.SetString("sealy.equip." + item.kind, item.id);
        PlayerPrefs.Save();
        if (Changed != null) Changed();
    }

    /// <summary>Colour at a point in time for Rainbow items; the plain colour otherwise.</summary>
    public static Color ColourNow(Item item, float offset = 0f)
    {
        if (item.pattern == Pattern.Rainbow) return Color.HSVToRGB(Mathf.Repeat(Time.time * 0.25f + offset, 1f), 0.45f, 1f);
        return item.colourA;
    }

    public static Color Hex(string hex)
    {
        Color c;
        ColorUtility.TryParseHtmlString("#" + hex, out c);
        return c;
    }

    // ------------------------------------------------------------------ ball sprites drawn in code

    private static readonly Dictionary<string, Sprite> ballSprites = new Dictionary<string, Sprite>();

    /// <summary>A round ball picture for a skin, in the game's cartoon style (dark outline, shine, shade).</summary>
    public static Sprite BallSprite(Item item, float pixelsPerUnit)
    {
        string key = item.id + "@" + pixelsPerUnit.ToString("0.0");
        Sprite s;
        if (ballSprites.TryGetValue(key, out s) && s != null) return s;

        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float c = (size - 1) * 0.5f, r = size * 0.5f - 1f;
        var rng = new System.Random(item.id.GetHashCode());
        var stars = new List<Vector3>();
        if (item.pattern == Pattern.Galaxy)
            for (int i = 0; i < 26; i++) stars.Add(new Vector3((float)rng.NextDouble() * size, (float)rng.NextDouble() * size, 1f + (float)rng.NextDouble() * 2.2f));

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - c) / r, dy = (y - c) / r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > 1f) { tex.SetPixel(x, y, Color.clear); continue; }
                Color baseCol = Fill(item, dx, dy, x, y, stars);
                // Light from the top left, shade to the bottom right.
                float shade = Mathf.Clamp01(0.5f + 0.5f * (-dx * 0.55f + dy * 0.75f));
                Color col = Color.Lerp(baseCol * 0.72f, baseCol, shade);
                col.a = 1f;
                // Shine.
                float hx = dx + 0.38f, hy = dy - 0.42f;
                float shine = Mathf.Clamp01(1f - Mathf.Sqrt(hx * hx * 1.6f + hy * hy * 2.6f) / 0.32f);
                col = Color.Lerp(col, Color.white, shine * 0.85f);
                // Outline.
                float edge = Mathf.Clamp01((d - 0.88f) / 0.04f);
                col = Color.Lerp(col, new Color(0.1f, 0.08f, 0.12f), edge);
                col.a = Mathf.Clamp01((1f - d) * r + 0.5f);
                tex.SetPixel(x, y, col);
            }
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        ballSprites[key] = s;
        return s;
    }

    private static Color Fill(Item item, float dx, float dy, int x, int y, List<Vector3> stars)
    {
        switch (item.pattern)
        {
            case Pattern.Stripes:
            {
                float a = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg + 180f;
                int band = Mathf.FloorToInt(a / 60f) % 3;
                return band == 0 ? item.colourA : band == 1 ? Color.white : item.colourB;
            }
            case Pattern.Melon:
            {
                float w = Mathf.Sin((dx * 1.2f + dy * 0.3f) * 14f);
                return w > 0.35f ? item.colourB : item.colourA;
            }
            case Pattern.Galaxy:
            {
                Color col = Color.Lerp(item.colourA, item.colourB, Mathf.Clamp01(0.5f + 0.5f * Mathf.Sin(dx * 3f + dy * 5f)) * 0.6f);
                foreach (var s in stars)
                {
                    float sd = Vector2.Distance(new Vector2(x, y), new Vector2(s.x, s.y));
                    if (sd < s.z) col = Color.Lerp(col, Color.white, 1f - sd / s.z);
                }
                return col;
            }
            case Pattern.Candy:
                return Mathf.Repeat((dx + dy) * 3.2f, 1f) < 0.5f ? item.colourA : item.colourB;
            case Pattern.Rainbow:
                return Color.HSVToRGB(Mathf.Repeat((dx + dy) * 0.3f + 0.5f, 1f), 0.65f, 1f);
            case Pattern.Gold:
                return Color.Lerp(item.colourA, item.colourB, Mathf.Clamp01(0.5f + 0.5f * Mathf.Sin((dx - dy) * 6f)) * 0.7f);
            default:
                return item.colourA;
        }
    }
}
