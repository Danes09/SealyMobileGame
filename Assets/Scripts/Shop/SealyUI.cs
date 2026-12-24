using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Small helpers to build UI in code: rounded boxes, outlined labels and juicy buttons.</summary>
public static class SealyUI
{
    private static Sprite round;

    public static Sprite Round
    {
        get
        {
            if (round != null) return round;
            const int size = 64, r = 24;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(r - x, x - (size - 1 - r), 0), dy = Mathf.Max(r - y, y - (size - 1 - r), 0);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d + 0.5f)));
                }
            tex.Apply();
            round = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            return round;
        }
    }

    public static RectTransform Rect(Transform parent, string name, Vector2 at, Vector2 size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = at;
        rt.sizeDelta = size;
        return rt;
    }

    public static Image Box(Transform parent, string name, Vector2 at, Vector2 size, Color colour)
    {
        var img = Rect(parent, name, at, size).gameObject.AddComponent<Image>();
        img.sprite = Round;
        img.type = Image.Type.Sliced;
        img.color = colour;
        img.raycastTarget = false;
        return img;
    }

    public static TextMeshProUGUI Label(Transform parent, string text, Vector2 at, float size, Color colour, float width = 1000f)
    {
        var t = Rect(parent, "Label", at, new Vector2(width, size * 2.6f)).gameObject.AddComponent<TextMeshProUGUI>();
        var theme = SealyUITheme.Current;
        t.font = theme != null && theme.font != null ? theme.font : Juice.Font;
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = colour;
        t.outlineWidth = 0.22f;
        t.outlineColor = new Color32(20, 24, 40, 255);
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    public static Button Button(Transform parent, string text, Vector2 at, Vector2 size, Color colour, Action onClick, float fontSize = 40f, bool round = false)
    {
        var img = Box(parent, "Button", at, size, colour);
        img.raycastTarget = true;
        // Without the cartoon pack: a darker lip under the button for a chunky look.
        var lip = Box(img.transform, "Lip", new Vector2(0f, -8f), size, colour * 0.7f);
        lip.transform.SetAsFirstSibling();
        lip.rectTransform.anchoredPosition = new Vector2(0f, -8f);
        var face = Box(img.transform, "Face", Vector2.zero, size, colour);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = face;
        img.color = Color.clear;
        if (round) img.gameObject.AddComponent<RoundButton>();
        Paint(face, lip, colour, true);
        var label = Label(img.transform, text, new Vector2(0f, 2f), fontSize, Color.white, size.x - 20f);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true;
        label.fontSizeMax = fontSize;
        label.fontSizeMin = fontSize * 0.5f;
        label.rectTransform.sizeDelta = new Vector2(size.x - 24f, size.y - 10f);
        b.onClick.AddListener(() => onClick());
        if (img.GetComponent<UIButtonJuice>() == null) img.gameObject.AddComponent<UIButtonJuice>();
        return b;
    }

    public static void SetButton(Button b, string text, Color colour, bool interactable = true)
    {
        var face = b.transform.Find("Face").GetComponent<Image>();
        var lip = b.transform.Find("Lip").GetComponent<Image>();
        Paint(face, lip, interactable ? colour : new Color(0.55f, 0.57f, 0.62f), interactable);
        b.GetComponentInChildren<TextMeshProUGUI>().text = text;
        b.interactable = interactable;
    }

    /// <summary>Gives a button its colour: a cartoon pack picture when there is one, else a flat rounded box.</summary>
    private static void Paint(Image face, Image lip, Color colour, bool interactable)
    {
        var theme = SealyUITheme.Current;
        bool round = face.transform.parent.GetComponent<RoundButton>() != null;
        var sprite = theme != null ? theme.ButtonFor(colour, round) : null;
        if (sprite != null)
        {
            face.sprite = sprite;
            face.type = round ? Image.Type.Simple : Image.Type.Sliced;
            face.preserveAspect = round;
            // Keep the rounded ends the same shape whatever the button's height.
            face.pixelsPerUnitMultiplier = sprite.rect.height / Mathf.Max(1f, face.rectTransform.rect.height);
            face.color = Color.white;
            lip.enabled = false;
        }
        else
        {
            face.color = colour;
            lip.color = colour * 0.7f;
            lip.enabled = true;
        }
    }

    /// <summary>A big rounded panel (cartoon pack popup when there is one).</summary>
    public static Image Panel(Transform parent, string name, Vector2 at, Vector2 size, Color fallback)
    {
        var img = Box(parent, name, at, size, fallback);
        var theme = SealyUITheme.Current;
        if (theme != null && theme.panel != null)
        {
            img.sprite = theme.panel;
            img.color = Color.white;
            img.pixelsPerUnitMultiplier = 2.2f;
        }
        return img;
    }

    /// <summary>A small picture, such as a coin or lock icon.</summary>
    public static Image Icon(Transform parent, Sprite sprite, Vector2 at, float size)
    {
        var img = Rect(parent, "Icon", at, new Vector2(size, size)).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.enabled = sprite != null;
        return img;
    }

    public static Canvas Screen(string name, int order)
    {
        var go = new GameObject(name);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        go.AddComponent<AutoMatch>();
        return canvas;
    }
}

/// <summary>Marks a button that uses the round cartoon picture (world map levels).</summary>
public class RoundButton : MonoBehaviour { }
