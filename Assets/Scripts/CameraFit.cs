using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Every level is 5 wide between its walls. On tall, narrow phones the camera only showed 4.5 of that, so the ball and
/// the penguins beside the walls went off the edge. This zooms the camera out just enough to show both walls.
/// Phones of 9:16 and wider keep the normal view.
/// </summary>
public static class CameraFit
{
    public const float NormalSize = 5f;
    private const float HalfWidth = 2.6f;      // the inside of the walls is 2.5 from the middle

    /// <summary>Tests only: pretend the screen has this shape (width / height). 0 = the real screen.</summary>
    public static float TestAspect;

    // Before the first scene, so the size is right before anything else measures the screen.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => Fit(scene);
    }

    private static void Fit(Scene scene)
    {
        var cam = Camera.main;
        if (cam == null || !cam.orthographic || !scene.name.StartsWith("GameLevel")) return;
        cam.orthographicSize = Mathf.Max(cam.orthographicSize, SizeFor(TestAspect > 0f ? TestAspect : cam.aspect, cam.transform.position.x));
    }

    /// <summary>The camera size that shows both walls on a screen of this shape.</summary>
    public static float SizeFor(float aspect, float cameraX)
    {
        return Mathf.Max(NormalSize, (HalfWidth + Mathf.Abs(cameraX)) / Mathf.Max(0.3f, aspect));
    }

    /// <summary>The boss floor: 15% wider than the normal view, or a little wider than a view that is already zoomed out.</summary>
    public static float ArenaSize(float levelSize)
    {
        return Mathf.Max(NormalSize * BossIntro.ArenaZoom, levelSize * 1.05f);
    }
}
