using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Sits on the level's full-screen TapZone and passes presses and drags to the DragStick.
/// Added by DragStick at start; nothing to set up by hand.
/// </summary>
public class DragStickZone : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
{
    [HideInInspector] public DragStick stick;

    public void OnPointerDown(PointerEventData eventData) { if (stick != null) stick.Press(eventData); }
    // Without this the knob would wait for the finger to move a few pixels before following it.
    public void OnInitializePotentialDrag(PointerEventData eventData) { eventData.useDragThreshold = false; }
    public void OnDrag(PointerEventData eventData) { if (stick != null) stick.Drag(eventData); }
    public void OnPointerUp(PointerEventData eventData) { if (stick != null) stick.Lift(eventData); }
}
