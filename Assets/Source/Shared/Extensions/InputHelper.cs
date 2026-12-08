using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BalloonParty.Shared.Extensions
{
    internal static class InputHelper
    {
        private static readonly List<RaycastResult> Hits = new();

        /// <summary>
        ///     True when the current primary pointer is over a uGUI element (a Button, a panel), so raw
        ///     <c>Input.GetMouseButton</c> world handlers can ignore taps the UI already consumed. Passes the
        ///     active touch's fingerId on device (the no-arg overload only tracks the mouse pointer); falls
        ///     back to the mouse pointer in the editor. Safe before an EventSystem exists (returns false).
        /// </summary>
        internal static bool PointerIsOverUI()
        {
            var events = EventSystem.current;
            if (events == null)
            {
                return false;
            }

            if (Input.touchCount > 0)
            {
                return events.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
            }

            return events.IsPointerOverGameObject();
        }

        /// <summary>
        ///     True when a tap at this screen position lands on a control (a button, a slider): the top-most UI under
        ///     it takes clicks. Casts against the UI itself rather than asking the event system, which hasn't seen a
        ///     touch on the frame it begins. A label or a backing under the point isn't a control.
        /// </summary>
        internal static bool IsOnUIControl(Vector2 screenPosition)
        {
            var events = EventSystem.current;
            if (events == null)
            {
                return false;
            }

            Hits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = screenPosition }, Hits);
            var onControl = Hits.Count > 0
                && ExecuteEvents.GetEventHandler<IPointerClickHandler>(Hits[0].gameObject) != null;
            Hits.Clear();
            return onControl;
        }
    }
}
