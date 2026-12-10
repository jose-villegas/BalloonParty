using System;
using System.Collections.Generic;
using BalloonParty.Audio;
using BalloonParty.Audio.Configuration;
using BalloonParty.Configuration;
using BalloonParty.Game;
using BalloonParty.Localization;
using BalloonParty.Shared.Quality;
using UniRx;

namespace BalloonParty.Tests.Game
{
    /// <summary>
    ///     The settings menu, the graphics quality, the language and the volume store as the settings controllers' tests
    ///     see them.
    /// </summary>
    internal sealed class FakeSettingsMenu : ISettingsMenuView
    {
        internal readonly Subject<float> Effects = new();
        internal readonly Subject<float> Music = new();
        internal readonly Subject<Unit> Closed = new();
        internal readonly Subject<GraphicsQualityChoice> Quality = new();
        internal readonly Subject<LanguageChoice> LanguagePressed = new();
        internal readonly Subject<Unit> Restart = new();
        internal readonly Subject<Unit> Quit = new();

        internal bool Open { get; private set; } = true;
        internal float ShownEffects { get; private set; } = -1f;
        internal float ShownMusic { get; private set; } = -1f;
        internal GraphicsQualityChoice? ShownQuality { get; private set; }
        internal GraphicsQuality? ShownDetected { get; private set; }
        internal LanguageChoice? ShownLanguage { get; private set; }
        internal Language? ShownDetectedLanguage { get; private set; }
        internal int QualityShows { get; set; }

        IObservable<float> ISettingsMenuView.EffectsChanged => Effects;

        IObservable<float> ISettingsMenuView.MusicChanged => Music;

        IObservable<GraphicsQualityChoice> ISettingsMenuView.QualityChosen => Quality;

        IObservable<LanguageChoice> ISettingsMenuView.LanguageChosen => LanguagePressed;

        IObservable<Unit> ISettingsMenuView.RestartPressed => Restart;

        IObservable<Unit> ISettingsMenuView.QuitPressed => Quit;

        IObservable<Unit> ISettingsMenuView.Closed => Closed;

        public void Show(float effects, float music)
        {
            ShownEffects = effects;
            ShownMusic = music;
            Open = true;
        }

        public void ShowQuality(GraphicsQualityChoice choice, GraphicsQuality detected)
        {
            ShownQuality = choice;
            ShownDetected = detected;
            QualityShows++;
        }

        public void ShowLanguage(LanguageChoice choice, Language detected)
        {
            ShownLanguage = choice;
            ShownDetectedLanguage = detected;
        }

        public void Hide()
        {
            Open = false;
        }
    }

    internal sealed class FakeQualitySelection : IGraphicsQualitySelection
    {
        private readonly ReactiveProperty<GraphicsQuality> _current = new(GraphicsQuality.Medium);

        public IReadOnlyReactiveProperty<GraphicsQuality> Current => _current;
        public IGraphicsQualityTier Tier => null;
        public GraphicsQuality Detected => GraphicsQuality.Medium;
        public GraphicsQualityChoice Choice { get; set; }
        internal int Saves { get; private set; }

        public void Choose(GraphicsQualityChoice choice)
        {
            Choice = choice;
        }

        public void Save()
        {
            Saves++;
        }

        public bool StepDownAuto()
        {
            return false;
        }
    }

    internal sealed class FakeLanguageSelection : ILanguageSelection
    {
        public LanguageChoice Choice { get; set; }
        public Language Detected => Language.ChineseSimplified;
        internal int Saves { get; private set; }

        public void Choose(LanguageChoice choice)
        {
            Choice = choice;
        }

        public void Save()
        {
            Saves++;
        }
    }

    internal sealed class FakeVolumeStore : IAudioVolumeStore
    {
        internal readonly Dictionary<AudioVolume, float> Levels = new();

        internal int Flushes { get; private set; }

        public float Read(AudioVolume volume, float fallback)
        {
            return Levels.TryGetValue(volume, out var level) ? level : fallback;
        }

        public void Write(AudioVolume volume, float level)
        {
            Levels[volume] = level;
        }

        public void Flush()
        {
            Flushes++;
        }
    }
}
