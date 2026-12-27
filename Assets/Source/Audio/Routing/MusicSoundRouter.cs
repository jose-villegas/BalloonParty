using System;
using BalloonParty.Configuration.Level;
using BalloonParty.Game.Danger;
using BalloonParty.Game.Flight;
using BalloonParty.Scenario;
using BalloonParty.Shared.Extensions;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.TimeOfDay;
using UniRx;
using VContainer.Unity;

namespace BalloonParty.Audio.Routing
{
    // Keep both textures running in phase with the scene so sunset never restarts a loop.
    internal sealed class MusicSoundRouter : IStartable, ITickable, IDisposable
    {
        private const float DangerMaxSemitones = 6f;
        private const float PitchLerpSeconds = 0.4f;

        private readonly ISoundPlayer _player;
        private readonly INavigation _navigation;
        private readonly IDangerLevel _dangerLevel;
        private readonly ITimeOfDayNight _timeOfDayNight;
        private readonly IFlightScope _flightScope;
        private readonly IActiveScenario _scenario;
        private readonly CompositeDisposable _subscriptions = new();

        private SoundHandle _launchHandle = SoundHandle.None;
        private SoundHandle _dayHandle = SoundHandle.None;
        private SoundHandle _nightHandle = SoundHandle.None;
        private bool _inFlight;
        private bool _isDucked;
        private bool _isPlaying;
        private bool _wasNight;
        private ScenarioKind _kind;

        public MusicSoundRouter(
            ISoundPlayer player,
            INavigation navigation,
            IDangerLevel dangerLevel,
            ITimeOfDayNight timeOfDayNight,
            IFlightScope flightScope,
            IActiveScenario scenario)
        {
            _player = player;
            _navigation = navigation;
            _dangerLevel = dangerLevel;
            _timeOfDayNight = timeOfDayNight;
            _flightScope = flightScope;
            _scenario = scenario;
        }

        public void Start()
        {
            _scenario.Current.Subscribe(OnScenarioChanged).AddTo(_subscriptions);
            _navigation.Current.Subscribe(OnNavigationChanged).AddTo(_subscriptions);
            _dangerLevel.Level.Subscribe(_ => ApplyPitch()).AddTo(_subscriptions);
            // Airborne only: ducking must lift the moment the shot dies, and the thrower always holds an
            // aiming ball — ducking on that would hold the music down permanently.
            _flightScope.IsAirborne.Subscribe(OnFlightChanged).AddTo(_subscriptions);
        }

        public void Tick()
        {
            if (!_isPlaying)
            {
                return;
            }

            // Detect loops silently killed by voice-limiter stealing or StopAllVoices. Clear the
            // stale handle so StartGameplay re-plays the loop, restoring music seamlessly.
            var revived = false;
            if (!_dayHandle.IsValid || !_player.IsAlive(_dayHandle))
            {
                _dayHandle = SoundHandle.None;
                revived = true;
            }

            if (!_nightHandle.IsValid || !_player.IsAlive(_nightHandle))
            {
                _nightHandle = SoundHandle.None;
                revived = true;
            }

            if (revived)
            {
                StartGameplay();
                ApplyVolume();
                ApplyPitch();
            }

            var night = _timeOfDayNight.IsNight;
            if (night != _wasNight)
            {
                _wasNight = night;
                ApplyVolume();
            }
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
            StopGameplay();
            if (_launchHandle.IsValid)
            {
                _player.Stop(_launchHandle);
            }
        }

        private void OnScenarioChanged(ScenarioShift shift)
        {
            if (_kind == shift.Kind)
            {
                return;
            }

            _kind = shift.Kind;
            if (_isPlaying)
            {
                // The outgoing voices finish their bank fades while the new pair rises.
                StopGameplay();
                StartGameplay();
                ApplyVolume();
                ApplyPitch();
            }
        }

        private void OnNavigationChanged(NavigationState state)
        {
            switch (state)
            {
                case NavigationState.Launch:
                    StopGameplay();
                    if (!_launchHandle.IsValid)
                    {
                        _launchHandle = _player.Play(GameSoundId.LaunchMusic, null);
                    }

                    break;

                case NavigationState.Game:
                    if (_launchHandle.IsValid)
                    {
                        _player.Stop(_launchHandle);
                        _launchHandle = SoundHandle.None;
                    }

                    _isDucked = false;
                    StartGameplay();
                    ApplyVolume();
                    ApplyPitch();
                    break;

                default:
                    _isDucked = true;
                    ApplyVolume();
                    break;
            }
        }

        private void OnFlightChanged(bool airborne)
        {
            _inFlight = airborne;
            ApplyVolume();
        }

        private void StartGameplay()
        {
            var (day, night) = _kind switch
            {
                ScenarioKind.Ground => (GameSoundId.MeadowDay, GameSoundId.MeadowNight),
                ScenarioKind.Water => (GameSoundId.WaterDay, GameSoundId.WaterNight),
                ScenarioKind.Paper => (GameSoundId.PaperDay, GameSoundId.PaperNight),
                _ => (GameSoundId.GameplayLoopDay, GameSoundId.GameplayLoopNight)
            };
            if (!_dayHandle.IsValid)
            {
                _dayHandle = _player.Play(day, null);
            }

            if (!_nightHandle.IsValid)
            {
                _nightHandle = _player.Play(night, null);
            }

            _wasNight = _timeOfDayNight.IsNight;
            _isPlaying = true;
        }

        private void ApplyPitch()
        {
            var semitones = _dangerLevel.Level.Value * DangerMaxSemitones;
            var pitch = (-semitones).SemitonesToPitchMultiplier();

            if (_dayHandle.IsValid)
            {
                _player.SetPitch(_dayHandle, pitch, PitchLerpSeconds);
            }

            if (_nightHandle.IsValid)
            {
                _player.SetPitch(_nightHandle, pitch, PitchLerpSeconds);
            }
        }

        // Keep the space audible under a shot. The inactive texture fades to silence.
        private void ApplyVolume()
        {
            var level = _isDucked ? 0.28f : _inFlight ? 0.55f : 1f;
            var night = _timeOfDayNight.IsNight;
            var dayFactor = night ? 0f : level;
            var nightFactor = night ? level : 0f;

            if (_dayHandle.IsValid)
            {
                _player.SetVolumeFactor(_dayHandle, dayFactor);
            }

            if (_nightHandle.IsValid)
            {
                _player.SetVolumeFactor(_nightHandle, nightFactor);
            }
        }

        private void StopGameplay()
        {
            if (_dayHandle.IsValid)
            {
                _player.Stop(_dayHandle);
                _dayHandle = SoundHandle.None;
            }

            if (_nightHandle.IsValid)
            {
                _player.Stop(_nightHandle);
                _nightHandle = SoundHandle.None;
            }

            _isPlaying = false;
        }
    }
}
