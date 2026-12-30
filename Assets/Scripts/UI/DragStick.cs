using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// The drag stick that steers Sealy. It rests at the bottom of the screen.
/// Press on it and drag, or press anywhere in the play area and the stick jumps under the finger.
/// Sealy swims the way the knob is pushed, faster the further it is pushed, and stops when it is let go.
/// On a PC the arrow keys or WASD do the same.
///
/// Lives in the SealyHUD prefab. Presses come from the level's full-screen TapZone,
/// which used to take taps: at start this script switches the tap control off and listens there instead.
/// </summary>
public class DragStick : MonoBehaviour
{
    public static DragStick Instance;

    [Tooltip("The round dish. Moves under the finger when the press starts away from it.")]
    public RectTransform stickBase;
    [Tooltip("The ball inside the dish that follows the finger.")]
    public RectTransform knob;
    [Tooltip("Fades the stick while Sealy cannot be steered (in the air, stunned, paused).")]
    public CanvasGroup visual;

    [Tooltip("How far the knob can travel from the centre, in canvas units.")]
    public float radius = 110f;
    [Tooltip("Pushes smaller than this share of the radius are ignored.")]
    [Range(0f, 0.5f)] public float deadZone = 0.14f;
    [Tooltip("Swim speed at the edge of the dead zone, as a share of full speed.")]
    [Range(0.1f, 1f)] public float slowestSpeed = 0.45f;

    /// <summary>The stick's push right now: x and y from -1 to 1. Zero when not held.</summary>
    public Vector2 Value { get; private set; }
    public bool Held { get; private set; }

    /// <summary>The JOYSTICK switch in Settings. Off: the stick is invisible but works the same.</summary>
    public static bool ShowStick
    {
        get { return PlayerPrefs.GetInt("sealy.stick.show", 1) == 1; }
        set { PlayerPrefs.SetInt("sealy.stick.show", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    /// <summary>How see-through the stick is: while held, resting, and while Sealy cannot be steered.</summary>
    public const float HeldAlpha = 0.6f, RestAlpha = 0.42f, IdleAlpha = 0.2f;

    /// <summary>The stick can be drawn smaller than it feels: the finger still travels the full distance (see HudFixes).</summary>
    [HideInInspector] public float drawnScale = 1f;

    private PlayerMovement player;
    private Vector2 homePosition;
    private Vector2 originScreen;
    private int pointerId;
    private bool steeringPlayer;
    private bool couldSteer;
    private float shownAlpha;

    private void Awake()
    {
        Instance = this;
        if (stickBase != null) homePosition = stickBase.anchoredPosition;
    }

    private void Start()
    {
        player = PlayerMovement.FindMain();
        HookPressZone();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnDisable()
    {
        Release();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) Release();
    }

    // The level already has a full-screen, see-through TapZone under the HUD buttons. Reuse it as the place to press.
    private void HookPressZone()
    {
        GameObject zone = null;
        var tap = FindFirstObjectByType<TapReceiver>(FindObjectsInactive.Include);
        if (tap != null)
        {
            tap.enabled = false;   // tap-to-swim is replaced by this stick
            zone = tap.gameObject;
            zone.SetActive(true);
        }
        else if (player != null && player.tapZone != null)
        {
            zone = player.tapZone;
            zone.SetActive(true);
        }

        if (zone == null)
        {
            Debug.LogWarning("DragStick: this level has no TapZone to press on, so only the keyboard can steer.");
            return;
        }

        var presses = zone.GetComponent<DragStickZone>();
        if (presses == null) presses = zone.AddComponent<DragStickZone>();
        presses.stick = this;
    }

    // ------------------------------------------------------------------ finger

    public void Press(PointerEventData data)
    {
        if (Held || stickBase == null || Time.timeScale <= 0f) return;

        Held = true;
        pointerId = data.pointerId;

        // A press on or near the dish grabs the knob where the dish is. A press anywhere else moves the dish there.
        Vector2 home = RectTransformUtility.WorldToScreenPoint(data.pressEventCamera, stickBase.position);
        float reach = radius * 1.35f * ScreenScale();
        if ((data.position - home).magnitude <= reach)
        {
            originScreen = home;
        }
        else
        {
            originScreen = data.position;
            MoveBaseTo(data.position, data.pressEventCamera);
        }

        Drag(data);
    }

    public void Drag(PointerEventData data)
    {
        if (!Held || data.pointerId != pointerId) return;

        Vector2 push = (data.position - originScreen) / ScreenScale() * drawnScale;   // canvas units
        push = Vector2.ClampMagnitude(push, radius);
        if (knob != null) knob.anchoredPosition = push;
        Value = push / radius;
    }

    public void Lift(PointerEventData data)
    {
        if (Held && data.pointerId == pointerId) Release();
    }

    public void Release()
    {
        Held = false;
        Value = Vector2.zero;
        if (knob != null) knob.anchoredPosition = Vector2.zero;
        if (stickBase != null) stickBase.anchoredPosition = homePosition;
    }

    private float ScreenScale()
    {
        float scale = stickBase.lossyScale.x;
        return scale > 0.0001f ? scale : 1f;
    }

    private void MoveBaseTo(Vector2 screenPoint, Camera cam)
    {
        var parent = (RectTransform)stickBase.parent;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, screenPoint, cam, out Vector3 world))
            stickBase.position = world;
    }

    // ------------------------------------------------------------------ steering

    private void Update()
    {
        if (player == null)
        {
            player = PlayerMovement.FindMain();
            if (player == null) return;
        }

        Vector2 push = Held ? Value : KeyboardPush();
        if (!Held && knob != null) knob.anchoredPosition = push * radius;

        bool canSteer = Time.timeScale > 0f && !TapReceiver.gameInputBlocked && player.isActiveAndEnabled && player.CanSteer;
        float strength = push.magnitude;

        if (canSteer)
        {
            if (strength > deadZone)
            {
                float speed = Mathf.Lerp(slowestSpeed, 1f, Mathf.InverseLerp(deadZone, 0.8f, strength));
                steeringPlayer = player.SetMoveInput(push / strength * speed);
            }
            else if (steeringPlayer || !couldSteer)
            {
                // Let go, or just back in the water with nothing held: stop and wait instead of swimming on.
                player.ReleaseMoveInput();
                steeringPlayer = false;
            }
        }
        couldSteer = canSteer;

        if (visual != null)
        {
            float target = !ShowStick ? 0f : !canSteer ? IdleAlpha : Held ? HeldAlpha : RestAlpha;
            shownAlpha = Mathf.MoveTowards(shownAlpha, target, Time.unscaledDeltaTime * 4f);
            visual.alpha = shownAlpha;
        }
    }

    private static Vector2 KeyboardPush()
    {
        var keys = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        return keys.sqrMagnitude > 1f ? keys.normalized : keys;
    }
}
