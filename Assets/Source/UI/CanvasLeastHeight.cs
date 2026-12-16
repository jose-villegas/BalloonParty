using UnityEngine;
using UnityEngine.UI;

namespace BalloonParty.UI
{
    /// <summary>
    ///     Keeps a scaled canvas at least so many canvas units tall. A scaler that matches between width and height
    ///     gives a squarer screen a shorter canvas, and what is stacked on it runs off the top and the bottom; here the
    ///     scaler leans further to matching the height instead, so everything draws a little smaller with more room
    ///     beside it. On a screen tall enough the scaler keeps its authored match.
    /// </summary>
    // Before the scaler's own Update, so a screen that changes shape is never scaled the old way for a frame.
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
    internal sealed class CanvasLeastHeight : MonoBehaviour
    {
        [Tooltip("The shortest the canvas may be, in canvas units.")]
        [SerializeField] [Min(1f)] private float _leastHeight = 346f;

        private Canvas _canvas;
        private CanvasScaler _scaler;
        private Vector2 _fitted;
        private float _authoredMatch;

        internal float LeastHeight => _leastHeight;

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            _scaler = GetComponent<CanvasScaler>();
            _authoredMatch = _scaler.matchWidthOrHeight;
            Fit();
        }

        private void Update()
        {
            Fit();
        }

        private void Fit()
        {
            var screen = _canvas.renderingDisplaySize;
            if (screen == _fitted || screen.x <= 0f || screen.y <= 0f)
            {
                return;
            }

            _fitted = screen;
            _scaler.matchWidthOrHeight = MatchFor(screen, _scaler.referenceResolution, _authoredMatch, _leastHeight);
        }

        /// <summary>
        ///     What a scaler must match between width (0) and height (1) on a screen <paramref name="screen" /> pixels
        ///     big for its canvas to be at least <paramref name="leastHeight" /> units tall: <paramref name="match" />
        ///     itself where that is tall enough already.
        /// </summary>
        internal static float MatchFor(Vector2 screen, Vector2 reference, float match, float leastHeight)
        {
            if (CameraFittedCanvas.CanvasSize(screen, reference, match).y >= leastHeight)
            {
                return match;
            }

            // The scaler's factor is 2 to the lerp of these, and the height wanted is the screen's over that factor.
            var logWidth = Mathf.Log(screen.x / reference.x, 2f);
            var logHeight = Mathf.Log(screen.y / reference.y, 2f);
            return Mathf.Max(match, Mathf.InverseLerp(logWidth, logHeight, Mathf.Log(screen.y / leastHeight, 2f)));
        }
    }
}
