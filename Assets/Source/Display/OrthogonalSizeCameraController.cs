using BalloonParty.Configuration;
using UnityEngine;
using VContainer;

namespace BalloonParty.Display
{
    internal class OrthogonalSizeCameraController : MonoBehaviour
    {
        [SerializeField] private Camera _camera;

        [Inject] private IGameDisplayConfiguration _displayConfig;

        /// <summary>The orthographic size that fits the screen as it is now.</summary>
        internal float FitSize => _displayConfig.GetOrthogonalSize();

        private void Start()
        {
            Apply();
        }

        // Every frame, as the screen can change shape while the game runs. A cinematic that zooms the camera
        // disables this for as long as it holds it.
        private void LateUpdate()
        {
            Apply();
        }

        private void Apply()
        {
            var size = FitSize;
            if (_camera != null && !Mathf.Approximately(_camera.orthographicSize, size))
            {
                _camera.orthographicSize = size;
            }
        }
    }
}
