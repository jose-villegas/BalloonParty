using UnityEngine;
using UnityEngine.EventSystems;

namespace BalloonParty.UI
{
    /// <summary>
    ///     Passes a tap on this object to a <see cref="ScaleDownButton" /> elsewhere, as if that button were tapped:
    ///     its press plays and its actions run. Needs a raycast target on this object. A hidden button is not pressed,
    ///     so tapping here after it has gone does nothing.
    /// </summary>
    [DisallowMultipleComponent]
    internal class TapRelay : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private ScaleDownButton _button;

        internal ScaleDownButton Button => _button;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_button != null && _button.isActiveAndEnabled)
            {
                _button.Play();
            }
        }
    }
}
