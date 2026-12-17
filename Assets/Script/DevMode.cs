using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Developer mode: every level is open, so any level can be tested without playing the ones before it.
/// It is ON by default for now. Turn it off or on by tapping the SEALY logo on the main menu 5 times quickly, or by pressing F9.
/// Before release, change OnByDefault to false.
/// Saved progress is not changed: turning dev mode off locks the levels again.
/// </summary>
public static class DevMode
{
    private const string Key = "sealy.devModeOn";
    private const bool OnByDefault = true;

    public static bool On
    {
        get { return PlayerPrefs.GetInt(Key, OnByDefault ? 1 : 0) == 1; }
        set
        {
            PlayerPrefs.SetInt(Key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded += (scene, mode) => Hook();
        Hook();
    }

    private static void Hook()
    {
        GameObject logo = GameObject.Find("Canvas/SealyMenu/Safe/Home/Logo");
        if (logo == null || logo.GetComponent<DevModeSwitch>() != null) return;
        logo.AddComponent<DevModeSwitch>();
    }
}

/// <summary>Sits on the menu logo: counts quick taps and shows the "DEV MODE" label.</summary>
public class DevModeSwitch : MonoBehaviour, IPointerClickHandler
{
    private const int TapsNeeded = 5;
    private const float TapWindow = 2.5f;

    private int taps;
    private float firstTap;
    private TMP_Text label;

    private void Start()
    {
        var image = GetComponent<Graphic>();
        if (image != null) image.raycastTarget = true;

        // Copy the Play button's text style for the label.
        var source = transform.parent.Find("Play/Label");
        if (source != null)
        {
            var copy = Instantiate(source.gameObject, transform.parent);
            copy.name = "DevModeLabel";
            label = copy.GetComponent<TMP_Text>();
            var rt = (RectTransform)copy.transform;
            var logoRect = (RectTransform)transform;
            rt.anchorMin = rt.anchorMax = logoRect.anchorMin;
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(700f, 70f);
            rt.anchoredPosition = logoRect.anchoredPosition + new Vector2(0f, -logoRect.rect.height * logoRect.pivot.y - 6f);
            label.fontSize = Mathf.Min(label.fontSize, 46f);
            label.enableAutoSizing = false;
            label.color = new Color(1f, 0.84f, 0.25f);
            label.text = "DEV MODE: ALL LEVELS OPEN";
            label.raycastTarget = false;
        }
        Refresh();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (Time.unscaledTime - firstTap > TapWindow)
        {
            taps = 0;
            firstTap = Time.unscaledTime;
        }

        taps++;
        if (taps >= TapsNeeded)
        {
            taps = 0;
            Toggle();
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F9)) Toggle();
    }

    private void Toggle()
    {
        DevMode.On = !DevMode.On;
        GameAudio.Play(DevMode.On ? "unlock" : "ui_back");
        Refresh();
    }

    private void Refresh()
    {
        if (label != null) label.gameObject.SetActive(DevMode.On);
        foreach (var button in FindObjectsByType<LevelButton>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            button.Refresh();
    }
}
