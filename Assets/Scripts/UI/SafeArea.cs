using UnityEngine;

/// <summary>
/// Keeps a full-screen UI holder inside the phone's safe area, clear of notches and rounded corners.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    private Rect applied;

    /// <summary>How much of the screen's top (camera hole) and bottom (gesture bar) is not safe, in units of a 1080 wide canvas.</summary>
    public static float TopInset { get { return Screen.width > 0 ? Mathf.Max(0f, Screen.height - Screen.safeArea.yMax) * 1080f / Screen.width : 0f; } }
    public static float BottomInset { get { return Screen.width > 0 ? Mathf.Max(0f, Screen.safeArea.yMin) * 1080f / Screen.width : 0f; } }

    private void OnEnable()
    {
        Apply();
    }

    private void Update()
    {
        if (applied != Screen.safeArea) Apply();
    }

    private void Apply()
    {
        Rect area = Screen.safeArea;
        applied = area;
        if (Screen.width <= 0 || Screen.height <= 0) return;

        var rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
        rect.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
