using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ExpandPuzzle
{
    /// <summary>
    /// Invisible scroll surface of the level overview: a tap beside the panel closes the overview,
    /// a drag scrolls it (the ScrollRect on the same object takes the drag) and does not close it.
    /// </summary>
    public class PickerBackdrop : MonoBehaviour, IPointerClickHandler
    {
        public Action closed;

        public void OnPointerClick(PointerEventData eventData)
        {
            float slop = Mathf.Max(12f, EventSystem.current != null ? EventSystem.current.pixelDragThreshold * 2f : 20f);
            if ((eventData.position - eventData.pressPosition).sqrMagnitude > slop * slop) return;   // that was a scroll
            if (closed != null) closed();
        }
    }

    /// <summary>
    /// Sits on a panel so that a tap on its background, title or the gaps between its buttons ends there.
    /// Without it the click travels up to the parent (the "tap beside the panel" surface) and closes the popup.
    /// </summary>
    public class ClickSwallow : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData eventData) { }
    }
}
