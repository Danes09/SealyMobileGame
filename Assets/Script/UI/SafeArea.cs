using UnityEngine;

/// <summary>
/// Keeps a full-screen UI holder inside the phone's safe area, clear of notches and rounded corners.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    private Rect applied;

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
