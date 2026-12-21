using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The inside of the level's walls and the height of the water, read live from the level's colliders
/// (they move up when the level moves to its top part). Used to keep Sealy, the ball and items in play.
/// </summary>
public static class PlayArea
{
    private static ulong sceneHandle = ulong.MaxValue;
    private static Collider2D left, right, top, bottom, water;

    private static void Find()
    {
        ulong handle = SceneManager.GetActiveScene().handle.GetRawData();
        if (handle == sceneHandle && left != null && left.gameObject.activeInHierarchy && water != null && water.gameObject.activeInHierarchy)
            return;

        sceneHandle = handle;
        left = right = top = bottom = water = null;
        foreach (Collider2D c in Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
        {
            if (c.isTrigger) continue;
            switch (c.name)
            {
                case "LeftWallCol": left = c; break;
                case "RightWallCol": right = c; break;
                case "TopWall": top = c; break;
                case "BottomCollider": bottom = c; break;
            }
            if (water == null && c.CompareTag("Water")) water = c;
        }
    }

    /// <summary>The space between the walls, floor and ceiling. False if the level has no walls.</summary>
    public static bool TryGet(out Rect inside)
    {
        Find();
        if (left == null || right == null || bottom == null)
        {
            inside = default(Rect);
            return false;
        }

        float xMin = left.bounds.max.x, xMax = right.bounds.min.x;
        float yMin = bottom.bounds.max.y;
        float yMax = top != null ? top.bounds.min.y : yMin + 20f;
        inside = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        return xMax > xMin && yMax > yMin;
    }

    /// <summary>Top of the water surface, or false if the level has none.</summary>
    public static bool TryWaterTop(out float y)
    {
        Find();
        y = water != null ? water.bounds.max.y : 0f;
        return water != null;
    }

    /// <summary>Moves a point inside the play area, keeping `margin` away from every side.</summary>
    public static Vector2 Clamp(Vector2 p, float margin, out bool moved)
    {
        moved = false;
        Rect r;
        if (!TryGet(out r)) return p;
        float x = Mathf.Clamp(p.x, r.xMin + margin, r.xMax - margin);
        float y = Mathf.Clamp(p.y, r.yMin + margin, r.yMax - margin);
        moved = !Mathf.Approximately(x, p.x) || !Mathf.Approximately(y, p.y);
        return new Vector2(x, y);
    }
}