using UnityEngine;

/// <summary>
/// A picture without bones that a hand carries: a spear, a shield. It follows the hand at any size, also when the puppet is
/// mirrored (Unity's Parent Constraint does not: its offset stays as long as in the drawing).
/// </summary>
[ExecuteAlways, DefaultExecutionOrder(5)]       // after the animation and the IK
public class PuppetHold : MonoBehaviour
{
    public Transform hand;
    [SerializeField] private Vector3 at;        // where it is, and which way it points, seen from the hand
    [SerializeField] private Vector3 way;

    /// <summary>Takes it the way it lies now.</summary>
    public void Take(Transform by)
    {
        hand = by;
        at = hand.InverseTransformPoint(transform.position);
        way = hand.InverseTransformPoint(transform.TransformPoint(Vector3.right)) - at;
    }

    private void LateUpdate()
    {
        if (hand == null || transform.parent == null) return;
        Vector3 here = transform.parent.InverseTransformPoint(hand.TransformPoint(at));
        Vector3 along = transform.parent.InverseTransformPoint(hand.TransformPoint(at + way)) - here;
        transform.localPosition = here;
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
    }
}
