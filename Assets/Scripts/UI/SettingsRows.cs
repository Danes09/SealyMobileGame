using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Adds ON/OFF rows to the settings card, copied from its VIBRATE row so they look the same.</summary>
public static class SettingsRows
{
    /// <summary>A new row right under VIBRATE; the rows below move down and the card grows. Returns the row's picture to fill in.</summary>
    public static Image AddUnderVibrate(AudioToggle.Kind kind, string name, string label)
    {
        AudioToggle vib = null, sound = null;
        foreach (var t in Object.FindObjectsByType<AudioToggle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.kind == AudioToggle.Kind.Vibration && t.transform.parent.Find("VibrateRowLabel") != null) vib = t;
            if (t.kind == kind) return null;
        }
        if (vib == null) return null;
        var card = (RectTransform)vib.transform.parent;
        foreach (var t in card.GetComponentsInChildren<AudioToggle>(true)) if (t.kind == AudioToggle.Kind.Sound) sound = t;
        if (sound == null) return null;
        float step = vib.transform.position.y - sound.transform.position.y;
        float stepLocal = Mathf.Abs(((RectTransform)vib.transform).anchoredPosition.y - ((RectTransform)sound.transform).anchoredPosition.y);
        float rowY = vib.transform.position.y;

        var kids = new List<Transform>();
        foreach (Transform c in card) kids.Add(c);
        var keep = new Dictionary<Transform, Vector3>();
        foreach (var c in kids) keep[c] = c.position.y < rowY - Mathf.Abs(step) * 0.4f ? c.position + new Vector3(0f, step, 0f) : c.position;
        card.sizeDelta += new Vector2(0f, stepLocal);
        card.anchoredPosition += new Vector2(0f, -stepLocal * (1f - card.pivot.y));
        foreach (var c in kids) c.position = keep[c];

        Image picture = null;
        foreach (var c in kids)
        {
            if (c != vib.transform && c.name != "VibrateRowLabel" && c.name != "VibrateRowIcon") continue;
            var copy = Object.Instantiate(c.gameObject, card);
            copy.transform.position = c.position + new Vector3(0f, step, 0f);
            var toggle = copy.GetComponent<AudioToggle>();
            if (toggle != null) { toggle.kind = kind; copy.name = name + "Toggle"; copy.SetActive(false); copy.SetActive(true); continue; }
            var text = copy.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (text != null) { text.text = label; copy.name = name + "RowLabel"; continue; }
            copy.name = name + "RowIcon";
            picture = copy.GetComponentInChildren<Image>(true);
        }
        return picture;
    }

    /// <summary>The JOYSTICK switch: OFF hides the stick, but dragging still steers.</summary>
    public static void AddJoystick()
    {
        var icon = AddUnderVibrate(AudioToggle.Kind.Joystick, "Joystick", "JOYSTICK");
        if (icon == null) return;
        icon.sprite = SealyShapes.Circle; icon.color = new Color(0.12f, 0.2f, 0.38f); icon.preserveAspect = true;
        SealyShapes.Picture(icon.transform, "Ring", SealyShapes.Ring, Vector2.zero, new Vector2(74f, 74f), new Color(1f, 1f, 1f, 0.8f));
        SealyShapes.Picture(icon.transform, "Knob", SealyShapes.Circle, new Vector2(8f, 8f), new Vector2(38f, 38f), new Color(0.35f, 0.75f, 1f));
        // The card got taller: back to the middle of the screen (a little low, its ribbon sticks out at the top).
        var card = (RectTransform)icon.transform.parent;
        while (card != null && card.Find("JoystickToggle") == null) card = card.parent as RectTransform;
        if (card != null) card.anchoredPosition = new Vector2(card.anchoredPosition.x, (card.pivot.y - 0.5f) * card.sizeDelta.y - 40f);
    }
}
