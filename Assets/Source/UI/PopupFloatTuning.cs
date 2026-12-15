using UnityEngine;

namespace BalloonParty.UI
{
    /// <summary>How every pop-up floats (<see cref="PopupFloat" />), in one asset they share.</summary>
    [CreateAssetMenu(menuName = "Configuration/Popup Float Tuning", fileName = "PopupFloatTuning")]
    internal sealed class PopupFloatTuning : ScriptableObject
    {
        [SerializeField] [Min(0.01f)] private float _inSeconds = 0.5f;
        [SerializeField] [Min(0.01f)] private float _outSeconds = 0.22f;

        [Tooltip("How far below its place it starts, and how far above it has drifted once gone, in canvas units.")]
        [SerializeField] [Min(0f)] private float _drift = 46f;

        [Tooltip("The scale it starts at.")]
        [SerializeField] [Range(0.5f, 1f)] private float _startScale = 0.86f;

        internal float InSeconds => _inSeconds;

        internal float OutSeconds => _outSeconds;

        internal float Drift => _drift;

        internal float StartScale => _startScale;
    }
}
