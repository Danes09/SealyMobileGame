using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Rewarded ads only: the player chooses to watch one to get something (coins, a skin, a level).
/// No banners, no ads between levels.
///
/// No ad network is connected yet, so a TEST AD screen stands in for the real ad.
/// To go live: add an ad SDK (for example Google AdMob or Unity LevelPlay), and in ShowRewarded call its
/// rewarded ad, calling onReward only from the SDK's "user earned reward" callback.
/// </summary>
public static class SealyAds
{
    private const int DailyCoinAds = 5;
    public const int CoinsPerAd = 100;

    public static bool Showing { get; private set; }

    public static int CoinAdsLeftToday
    {
        get
        {
            string day = DateTime.Now.ToString("yyyyMMdd");
            if (PlayerPrefs.GetString("sealy.ads.day", "") != day) return DailyCoinAds;
            return Mathf.Max(0, DailyCoinAds - PlayerPrefs.GetInt("sealy.ads.count", 0));
        }
    }

    public static void CountCoinAd()
    {
        string day = DateTime.Now.ToString("yyyyMMdd");
        if (PlayerPrefs.GetString("sealy.ads.day", "") != day) { PlayerPrefs.SetString("sealy.ads.day", day); PlayerPrefs.SetInt("sealy.ads.count", 0); }
        PlayerPrefs.SetInt("sealy.ads.count", PlayerPrefs.GetInt("sealy.ads.count", 0) + 1);
        PlayerPrefs.Save();
    }

    /// <summary>Shows a rewarded ad. onReward runs only if the ad was watched to the end.</summary>
    public static void ShowRewarded(string placement, Action onReward)
    {
        if (Showing) return;
        TestAd.Show(placement, onReward);
    }

    // A stand-in ad: a full screen with a 5 second countdown, then a close button that gives the reward.
    private class TestAd : MonoBehaviour
    {
        public static void Show(string placement, Action onReward)
        {
            var go = new GameObject("TestRewardedAd");
            DontDestroyOnLoad(go);
            go.AddComponent<TestAd>().StartCoroutine(go.GetComponent<TestAd>().Run(placement, onReward));
        }

        private IEnumerator Run(string placement, Action onReward)
        {
            Showing = true;
            float oldScale = Time.timeScale;
            Time.timeScale = 0f;
            GameAudio.DuckMusic(6f);

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            gameObject.AddComponent<GraphicRaycaster>();

            var bg = SealyUI.Box(transform, "Back", Vector2.zero, new Vector2(4000f, 4000f), new Color(0.06f, 0.07f, 0.12f, 0.97f));
            bg.rectTransform.anchorMin = bg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            var title = SealyUI.Label(transform, "TEST AD", new Vector2(0f, 220f), 90f, new Color(1f, 0.86f, 0.3f));
            SealyUI.Label(transform, "A real rewarded ad plays here\nonce an ad network is connected.", new Vector2(0f, 60f), 40f, Color.white);
            var count = SealyUI.Label(transform, "5", new Vector2(0f, -120f), 120f, Color.white);

            bool done = false;
            for (int i = 5; i > 0; i--) { count.text = i.ToString(); yield return new WaitForSecondsRealtime(1f); }
            count.text = "";
            SealyUI.Button(transform, "CLAIM REWARD", new Vector2(0f, -140f), new Vector2(560f, 150f), new Color(0.35f, 0.8f, 0.35f), () => done = true);
            while (!done) yield return null;

            Time.timeScale = oldScale;
            Showing = false;
            Destroy(gameObject);
            if (onReward != null) onReward();
        }
    }
}
