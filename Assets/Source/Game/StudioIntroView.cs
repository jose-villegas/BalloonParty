using BalloonParty.Audio;
using BalloonParty.Audio.Configuration;
using BalloonParty.Shared.Diagnostics;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using VContainer;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The studio's logo, played once as the app opens, over the launch screen. Coming back to the launch screen
    ///     from a run loads the Launcher scene again, and the logo doesn't play then.
    /// </summary>
    internal class StudioIntroView : MonoBehaviour
    {
        [SerializeField] private VideoPlayer _player;
        [SerializeField] private AudioSource _sound;
        [SerializeField] private RawImage _screen;

        private static bool _played;

        private void Awake()
        {
            if (_played || _player == null || _player.clip == null)
            {
                // Inactive first, so its Start never runs.
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            _played = true;
        }

        private void Start()
        {
            _player.started += OnStarted;
            _player.loopPointReached += OnFinished;
            _player.errorReceived += OnError;
            _player.Play();
        }

        // The logo's sound goes through the effects' group, so the player's effects volume sets it.
        [Inject]
        internal void Construct(IAudioMixerRouter mixer)
        {
            _sound.outputAudioMixerGroup = mixer.GroupFor(SfxChannel.UI);
        }

        // Enter Play Mode Options can keep statics between play sessions, and each one is an app opening.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearOnPlay()
        {
            _played = false;
        }

        // The screen stays hidden over the logo's own background colour until the first frame is ready.
        private void OnStarted(VideoPlayer player)
        {
            _screen.texture = player.texture;
            _screen.enabled = true;
        }

        private void OnFinished(VideoPlayer player)
        {
            Destroy(gameObject);
        }

        private void OnError(VideoPlayer player, string message)
        {
            Log.Warn("Launch", $"The studio logo can't play: {message}", this);
            Destroy(gameObject);
        }
    }
}
