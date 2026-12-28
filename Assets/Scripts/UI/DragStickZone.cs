using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Sits on the level's full-screen TapZone and passes presses and drags to the DragStick.
/// While the ball is held in slow motion (KickAim), a press above the water picks a target instead.
/// Secelia's air leap and quick escapes (SealAbilities) take a press next; every other press steers.
/// Added by DragStick at start; nothing to set up by hand.
/// </summary>
public class DragStickZone : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
{
    [HideInInspector] public DragStick stick;

    public void OnPointerDown(PointerEventData eventData) { if (!KickAim.Press(eventData) && !SealAbilities.Press(eventData) && stick != null) stick.Press(eventData); }
    // Without this the knob would wait for the finger to move a few pixels before following it.
    public void OnInitializePotentialDrag(PointerEventData eventData) { eventData.useDragThreshold = false; }
    public void OnDrag(PointerEventData eventData) { if (!KickAim.Drag(eventData) && stick != null) stick.Drag(eventData); }
    public void OnPointerUp(PointerEventData eventData) { if (!KickAim.Lift(eventData) && stick != null) stick.Lift(eventData); }
}
