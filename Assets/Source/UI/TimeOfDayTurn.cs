using BalloonParty.Shared.Extensions;
using BalloonParty.Shared.SceneLight;
using UnityEngine;
using VContainer;

namespace BalloonParty.UI
{
    /// <summary>
    ///     Turns a RectTransform about its pivot so its right side faces the time-of-day light: a shine drawn facing
    ///     right sits on the lit side, as a highlight placed by <see cref="TimeOfDayOrbit" /> does. For a shine that
    ///     has a direction of its own, such as an arc along a ring, which moving alone would leave pointing the
    ///     wrong way.
    /// </summary>
    internal class TimeOfDayTurn : MonoBehaviour
    {
        [Inject] private ISceneLightRuntime _lightRuntime;

        private void LateUpdate()
        {
            if (_lightRuntime == null)
            {
                return;
            }

            transform.localRotation = Quaternion.Euler(0f, 0f, _lightRuntime.CurrentDirection.Angle01() * 360f);
        }
    }
}
