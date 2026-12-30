using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

/// <summary>
/// In-app purchases with Unity IAP 5: coin packs, prize tickets (only while PrizeMachine.Selling), the Golden pack (golden ball, trail and Sealy), Secelia and Tuf (before they are free).
/// The product ids must match the ones made in Google Play Console / App Store Connect.
/// When no store is connected (editor, Windows test build, dev mode), purchases are simulated as TEST purchases.
/// </summary>
public static class SealyIAP
{
    public const string CoinsSmall = "com.musidevgames.sealybounce.coins_small";
    public const string CoinsMedium = "com.musidevgames.sealybounce.coins_medium";
    public const string CoinsBig = "com.musidevgames.sealybounce.coins_big";
    public const string GoldenPack = "com.musidevgames.sealybounce.golden_pack";
    public const string PiratePack = "com.musidevgames.sealybounce.pirate_pack";
    public const string TicketsSmall = "com.musidevgames.sealybounce.tickets_small";
    public const string TicketsBig = "com.musidevgames.sealybounce.tickets_big";
    public const string Secelia = "com.musidevgames.sealybounce.seal_secelia";
    public const string Tuf = "com.musidevgames.sealybounce.seal_tuf";

    public class Pack
    {
        public string id, name, fallbackPrice;
        public int coins;
        public int tickets;
        public bool consumable = true;
        public bool inShop = true;      // false: sold on another screen (the seal screen)
    }

    public static readonly List<Pack> Packs = new List<Pack>
    {
        new Pack { id = CoinsSmall, name = "BAG OF COINS", coins = 1000, fallbackPrice = "$0.99" },
        new Pack { id = CoinsMedium, name = "CHEST OF COINS", coins = 3500, fallbackPrice = "$2.99" },
        new Pack { id = CoinsBig, name = "TREASURE", coins = 8000, fallbackPrice = "$5.99" },
        new Pack { id = GoldenPack, name = "GOLDEN PACK", coins = 0, consumable = false, fallbackPrice = "$1.99" },
        new Pack { id = PiratePack, name = "PIRATE PACK", coins = 0, consumable = false, fallbackPrice = "$2.99" },
        new Pack { id = TicketsSmall, name = "5 TICKETS", tickets = 5, inShop = false, fallbackPrice = "$1.99" },
        new Pack { id = TicketsBig, name = "12 TICKETS", tickets = 12, inShop = false, fallbackPrice = "$3.99" },
        new Pack { id = Secelia, name = "SECELIA", coins = 0, consumable = false, inShop = false, fallbackPrice = "$1.99" },
        new Pack { id = Tuf, name = "TUF", coins = 0, consumable = false, inShop = false, fallbackPrice = "$1.99" },
    };

    private static StoreController store;
    private static bool connecting, connected;
    private static Action<bool, string> pending;
    private static string pendingId;

    /// <summary>True when a real store is connected; false means purchases are TEST purchases.</summary>
    public static bool StoreReady { get { return connected; } }

    public static async void Init()
    {
        if (store != null || connecting) return;
#if !(UNITY_ANDROID || UNITY_IOS) || UNITY_EDITOR
        // PC and editor: no real store, purchases are TEST purchases at the listed prices.
        return;
#else
        connecting = true;
        try
        {
            store = UnityIAPServices.StoreController();
            store.OnPurchasePending += OnPending;
            store.OnPurchaseFailed += OnFailed;
            await store.Connect();
            var defs = new List<ProductDefinition>();
            foreach (var p in Packs) defs.Add(new ProductDefinition(p.id, p.consumable ? ProductType.Consumable : ProductType.NonConsumable));
            store.FetchProducts(defs);
            connected = true;
        }
        catch (Exception e)
        {
            Debug.Log("SealyIAP: no store (" + e.Message + "); purchases will be TEST purchases");
            connected = false;
        }
        connecting = false;
#endif
    }

    public static string PriceText(Pack pack)
    {
        if (connected && store != null)
        {
            var product = store.GetProductById(pack.id);
            if (product != null && product.metadata != null && !string.IsNullOrEmpty(product.metadata.localizedPriceString))
                return product.metadata.localizedPriceString;
        }
        return pack.fallbackPrice;
    }

    public static bool OwnsGolden { get { return PlayerPrefs.GetInt("sealy.iap.golden", 0) == 1; } }

    /// <summary>True when a one-time pack was already bought.</summary>
    public static bool Owns(Pack pack)
    {
        if (pack.consumable) return false;
        // Every piece came out of the prize machine: nothing left to buy.
        if (pack.id == PiratePack || pack.id == GoldenPack) return Cosmetics.All.TrueForAll(i => i.productId != pack.id || Cosmetics.Owned(i));
        var seal = Seals.All.Find(s => s.productId == pack.id);
        return seal != null && Seals.Bought(seal.kind);
    }

    /// <summary>Buys a pack. The callback says if it worked, and a message for the player.</summary>
    public static void Buy(Pack pack, Action<bool, string> done)
    {
        if (Owns(pack)) { done(true, "ALREADY OWNED"); return; }
        if (pack.tickets > 0 && !PrizeMachine.Selling) { done(false, "NOT FOR SALE"); return; }
        var product = connected && store != null ? store.GetProductById(pack.id) : null;
        if (product == null || !product.availableToPurchase)
        {
            // No store: grant it as a test purchase so the shop can be tried out. Never in a release build.
            if (Application.isEditor || Debug.isDebugBuild || DevMode.On)
            {
                Grant(pack.id);
                done(true, "TEST PURCHASE");
            }
            else done(false, "STORE NOT AVAILABLE");
            return;
        }
        pending = done;
        pendingId = pack.id;
        store.PurchaseProduct(product);
    }

    private static void OnPending(PendingOrder order)
    {
        foreach (var item in order.CartOrdered.Items())
            Grant(item.Product.definition.id);
        store.ConfirmPurchase(order);
        if (pending != null) { pending(true, "THANK YOU!"); pending = null; }
    }

    private static void OnFailed(FailedOrder order)
    {
        if (pending != null) { pending(false, "PURCHASE CANCELLED"); pending = null; }
    }

    private static void Grant(string id)
    {
        var pack = Packs.Find(p => p.id == id);
        if (pack == null) return;
        if (pack.coins > 0) PlayerSave.AddCoins(pack.coins);
        PrizeMachine.AddTickets(pack.tickets);
        var seal = Seals.All.Find(s => s.productId == id);
        if (seal != null) Seals.Give(seal.kind);
        if (id == GoldenPack) PlayerPrefs.SetInt("sealy.iap.golden", 1);
        foreach (var item in Cosmetics.All)
            if (item.productId == id) Cosmetics.Give(item);
        PlayerPrefs.Save();
    }
}
