using BalloonParty.UI;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace BalloonParty.Audio.View
{
    /// <summary>
    ///     Drop-in component that plays a configurable <see cref="GameSoundId"/> when its button is pressed: the
    ///     sibling <see cref="ScaleDownButton"/>, whose presses include a <see cref="TapRelay"/>'s, or without one the
    ///     sibling <see cref="Button"/>. Can also be wired by hand to UnityEvents, Animator events, or called from code.
    /// </summary>
    /// <remarks>
    ///     The launch and the game's scopes each inject the emitters of the scenes loaded as they build, shown or
    ///     hidden (<c>GameScopeRegistration.InjectUiSfxEmitters</c>). One instantiated later must be injected by whoever
    ///     makes it, otherwise the sound player is null and <see cref="Play"/> does nothing.
    /// </remarks>
    [DisallowMultipleComponent]
    internal sealed class UiSfxEmitter : MonoBehaviour
    {
        [SerializeField] private GameSoundId _soundId = GameSoundId.None;
        [Tooltip("When true, plays on a press of the sibling ScaleDownButton, or Button.")]
        [SerializeField] private bool _autoBindButton = true;

        [Inject] private ISoundPlayer _player;

        private ScaleDownButton _press;
        private Button _button;

        private void Awake()
        {
            if (!_autoBindButton)
            {
                return;
            }

            if (TryGetComponent(out _press))
            {
                _press.Pressed += Play;
            }
            else if (TryGetComponent(out _button))
            {
                _button.onClick.AddListener(Play);
            }
        }

        private void OnDestroy()
        {
            if (_press != null)
            {
                _press.Pressed -= Play;
            }

            if (_button != null)
            {
                _button.onClick.RemoveListener(Play);
            }
        }

        public void Play()
        {
            if (_soundId == GameSoundId.None || _player == null)
            {
                return;
            }

            _player.Play(_soundId, null);
        }
    }
}
