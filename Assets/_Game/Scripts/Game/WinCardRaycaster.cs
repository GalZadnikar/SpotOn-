using UnityEngine;
using UnityEngine.UI;

namespace ExpandPuzzle
{
    /// <summary>
    /// Raycaster for the win card's camera canvas. The HUD is a screen-space overlay canvas that holds a
    /// full-screen swipe pad (or the floating joystick), and Unity's EventSystem ranks every overlay canvas
    /// above every camera canvas, so the pad took the taps meant for Replay / Next. This raycaster ranks the
    /// win card above the HUD (sorting order 0) but below the tutorial overlay (sorting order 500).
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class WinCardRaycaster : GraphicRaycaster
    {
        [Tooltip("Compared with the sorting order of overlay canvases: higher wins the tap.")]
        public int priority = 100;

        public override int sortOrderPriority { get { return priority; } }
    }
}
