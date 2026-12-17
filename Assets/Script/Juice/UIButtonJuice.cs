using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Makes a button feel pressed: it squashes on touch, springs back on release and plays a click.
/// Added automatically to every button when a scene loads. Add it by hand only to pick a different sound.
/// </summary>
[RequireComponent(typeof(Button))]
public class UIButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Tooltip("Sound from the audio library played on click.")]
    public string sound = "ui_click";
    [Tooltip("Sound played when the button is pressed while disabled.")]
    public string lockedSound = "ui_locked";

    private Button button;
    private Vector3 baseScale;
    private float current = 1f;     // scale multiplier now
    private float target = 1f;
    private float velocity;
    private float wiggle;           // seconds of "no" wiggle left

    private void Awake()
    {
        button = GetComponent<Button>();
        baseScale = transform.localScale;
        button.onClick.AddListener(OnClick);
    }

    private void OnDisable()
    {
        current = target = 1f;
        velocity = 0f;
        wiggle = 0f;
        transform.localScale = baseScale;
        transform.localRotation = Quaternion.identity;
    }

    private void OnClick()
    {
        GameAudio.Play(sound, 1f, 0.03f);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!button.interactable)
        {
            GameAudio.Play(lockedSound, 0.8f, 0.03f);
            wiggle = 0.3f;
            return;
        }
        target = 0.9f;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        target = 1f;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        target = 1f;
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        // A light spring gives a small overshoot when the button is released.
        velocity += (target - current) * 420f * dt;
        velocity *= Mathf.Exp(-16f * dt);
        current += velocity * dt;
        transform.localScale = baseScale * current;

        if (wiggle > 0f)
        {
            wiggle -= dt;
            float angle = wiggle > 0f ? Mathf.Sin(wiggle * 60f) * 6f * (wiggle / 0.3f) : 0f;
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
