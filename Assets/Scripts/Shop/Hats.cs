using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Puts the worn hat on a picture of a seal, in a level or in a menu. The hat pictures (Resources/Hats, 512 x 512) are all drawn
/// around the same head: a circle in the middle, 112 from the bottom, 128 wide from its middle. So a hat only needs to know
/// where the head is in the seal's picture, and turning the hat around that point tilts it over the head.
/// </summary>
public static class Hats
{
    public const string Name = "Hat";
    private const float Radii = 4f, PivotY = 112f / 512f, Tilt = 16f;

    // The head in a seal's picture, as parts of the picture's width: middle, top of the head, size of the head's circle.
    private struct Head { public float x, top, r; public Head(float x, float top, float r) { this.x = x; this.top = top; this.r = r; } }

    private static Head HeadOf(Sprite s, bool headOnly)
    {
        if (headOnly) return new Head(0.5f, 0.05f, 0.42f);
        switch (s.texture != null ? s.texture.name : "")
        {
            case "sealy": return new Head(0.489f, 0.003f, 0.411f);
            case "secelia": return new Head(0.5f, 0f, 0.445f);
            case "tuf": return new Head(0.51f, 0.005f, 0.376f);
            case "Sealie_Swim_North": return new Head(0.498f, 0.078f, 0.205f);
            default: return new Head(0.509f, 0.053f, 0.254f);       // Sealy's swim pictures (512 x 512)
        }
    }

    /// <summary>The picture of a hat, turned around the middle of the head.</summary>
    public static Sprite Picture(Cosmetics.Item item)
    {
        if (item == null || string.IsNullOrEmpty(item.picture)) return null;
        Sprite s;
        if (pictures.TryGetValue(item.id, out s) && s != null) return s;
        var tex = Resources.Load<Texture2D>("Hats/" + item.picture);
        if (tex == null) return null;
        s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, PivotY), 100f, 0, SpriteMeshType.FullRect);
        pictures[item.id] = s;
        return s;
    }
    private static readonly System.Collections.Generic.Dictionary<string, Sprite> pictures = new System.Collections.Generic.Dictionary<string, Sprite>();

    private static Quaternion Turn { get { return Quaternion.Euler(0f, 0f, -Tilt * Cosmetics.HatTilt); } }

    /// <summary>On a seal in a level. A null item (or NO HAT) takes the hat off.</summary>
    public static void Wear(SpriteRenderer seal, Cosmetics.Item item, bool headOnly = false)
    {
        if (seal == null) return;
        var old = seal.transform.Find(Name);
        var picture = Picture(item);
        if (picture == null || seal.sprite == null) { if (old != null) { old.name = "OldHat"; old.gameObject.SetActive(false); Object.Destroy(old.gameObject); } return; }
        var sr = old != null ? old.GetComponent<SpriteRenderer>() : new GameObject(Name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(seal.transform, false);
        sr.sprite = picture;
        sr.sortingLayerID = seal.sortingLayerID;
        sr.sortingOrder = seal.sortingOrder + 1;
        var s = seal.sprite;
        var h = HeadOf(s, headOnly);
        float w = s.rect.width, ppu = s.pixelsPerUnit;
        sr.transform.localPosition = new Vector3((h.x * w - s.pivot.x) / ppu, (s.rect.height - (h.top + h.r) * w - s.pivot.y) / ppu, 0f);
        sr.transform.localScale = Vector3.one * (Radii * h.r * w / ppu / picture.bounds.size.x);
        sr.transform.localRotation = Turn;
    }

    /// <summary>On the head bone of a puppet. Rest undoes the turn the bone was drawn with, size is half the width of the head.</summary>
    public static void Wear(Transform bone, Vector3 at, Quaternion rest, float size, int order, SpriteRenderer like, Cosmetics.Item item)
    {
        var old = bone.Find(Name);
        var picture = Picture(item);
        if (picture == null) { if (old != null) { old.name = "OldHat"; old.gameObject.SetActive(false); Object.Destroy(old.gameObject); } return; }
        var sr = old != null ? old.GetComponent<SpriteRenderer>() : new GameObject(Name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(bone, false);
        sr.sprite = picture;
        sr.sortingLayerID = like.sortingLayerID;
        sr.sortingOrder = order;
        sr.transform.localPosition = at;
        sr.transform.localRotation = rest * Turn;
        sr.transform.localScale = Vector3.one * (Radii * size / picture.bounds.size.x);
    }

    /// <summary>On a seal in a menu (menu, map, seal screen, shop).</summary>
    public static Image Wear(Image seal, Cosmetics.Item item)
    {
        if (seal == null) return null;
        var old = seal.transform.Find(Name);
        if (old != null) { old.name = "OldHat"; old.gameObject.SetActive(false); Object.Destroy(old.gameObject); }
        var picture = Picture(item);
        if (picture == null || seal.sprite == null) return null;
        var s = seal.sprite;
        var h = HeadOf(s, false);
        float w = s.rect.width, high = s.rect.height;
        var box = seal.rectTransform.rect;
        float k = Mathf.Min(box.width / w, box.height / high);          // the picture keeps its shape inside its box
        var img = SealyUI.Icon(seal.transform, picture, Vector2.zero, Radii * h.r * w * k);
        img.name = Name;
        img.rectTransform.pivot = new Vector2(0.5f, PivotY);
        img.rectTransform.anchoredPosition = new Vector2((h.x - 0.5f) * w * k, (high * 0.5f - (h.top + h.r) * w) * k);
        img.rectTransform.localRotation = Turn;
        return img;
    }
}

/// <summary>Keeps a menu picture of Sealy in the worn colour and hat, also right after a change in the shop.</summary>
public class WornLook : MonoBehaviour
{
    private void OnEnable() { Cosmetics.Changed += Apply; Apply(); }
    private void OnDisable() { Cosmetics.Changed -= Apply; }

    private void Apply()
    {
        var img = GetComponent<Image>();
        if (img == null) return;
        img.color = Cosmetics.ColourNow(Cosmetics.Equipped(Cosmetics.Kind.Sealy));
        Hats.Wear(img, Cosmetics.Equipped(Cosmetics.Kind.Hat));
    }
}
