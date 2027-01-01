using System;
using System.Collections.Generic;
using BalloonParty.Audio;
using BalloonParty.Audio.Configuration;
using BalloonParty.Configuration;
using BalloonParty.Game;
using BalloonParty.Haptics;
using BalloonParty.Shared.Quality;
using Shared.Localization;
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
        internal readonly Subject<float> Vibration = new();
        internal readonly Subject<Unit> Closed = new();
        internal readonly Subject<GraphicsQualityChoice> Quality = new();
        internal readonly Subject<int> LanguagePicks = new();
        internal readonly Subject<Unit> Restart = new();
        internal readonly Subject<Unit> Quit = new();

        internal bool Open { get; private set; } = true;
        internal float ShownEffects { get; private set; } = -1f;
        internal float ShownMusic { get; private set; } = -1f;
        internal float ShownVibration { get; private set; } = -1f;
        internal bool? VibrationShown { get; private set; }
        internal GraphicsQualityChoice? ShownQuality { get; private set; }
        internal GraphicsQuality? ShownDetected { get; private set; }
        internal bool LanguageShown { get; private set; }
        internal Language ShownLanguage { get; private set; }
        internal Language ShownDetectedLanguage { get; private set; }
        internal IReadOnlyList<Language> ListedLanguages { get; private set; }
        internal int QualityShows { get; set; }

        IObservable<float> ISettingsMenuView.EffectsChanged => Effects;

        IObservable<float> ISettingsMenuView.MusicChanged => Music;

        IObservable<float> ISettingsMenuView.VibrationChanged => Vibration;

        IObservable<GraphicsQualityChoice> ISettingsMenuView.QualityChosen => Quality;

        IObservable<int> ISettingsMenuView.LanguagePicked => LanguagePicks;

        IObservable<Unit> ISettingsMenuView.RestartPressed => Restart;

        IObservable<Unit> ISettingsMenuView.QuitPressed => Quit;

        IObservable<Unit> ISettingsMenuView.Closed => Closed;

        public void Show(float effects, float music)
        {
            ShownEffects = effects;
            ShownMusic = music;
            Open = true;
        }

        public void ShowVibration(float level, bool supported)
        {
            ShownVibration = level;
            VibrationShown = supported;
        }

        public void ShowQuality(GraphicsQualityChoice choice, GraphicsQuality detected)
        {
            ShownQuality = choice;
            ShownDetected = detected;
            QualityShows++;
        }

        public void ShowLanguages(IReadOnlyList<Language> languages, Language choice, Language detected)
        {
            LanguageShown = true;
            ListedLanguages = languages;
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

        public void KeepAutoStep()
        {
        }

        public void UndoAutoStep()
        {
        }
    }

    /// <summary>English, Spanish and Simplified Chinese, the device's Chinese; Auto to start with.</summary>
    internal sealed class FakeLanguageSelection : ILanguageSelection
    {
        private readonly LanguageSet _languages = LanguageSet.Parse(new[]
        {
            "@code = en\n@name = English\n@plural = one",
            "@code = es\n@name = Español\n@plural = one",
            "@code = zh-Hans\n@name = 简体中文\n@plural = none"
        });

        public Language Choice { get; set; }
        public Language Detected => _languages.Find("zh-Hans");
        public IReadOnlyList<Language> Languages => _languages.All;
        internal int Saves { get; private set; }

        public void Choose(Language language)
        {
            Choice = language;
        }

        internal Language Find(string code)
        {
            return _languages.Find(code);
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

    /// <summary>The vibration strength, kept in memory, counting the slider's pulses and the saves.</summary>
    internal sealed class FakeVibration : IVibrationSetting
    {
        private readonly ReactiveProperty<float> _level = new(1f);

        public IReadOnlyReactiveProperty<float> Level => _level;

        public bool Supported { get; set; } = true;

        internal int Previews { get; private set; }

        internal int Notches { get; private set; }

        internal int Saves { get; private set; }

        public void Set(float level)
        {
            _level.Value = level;
        }

        public void Preview()
        {
            Previews++;
        }

        public void Notch()
        {
            Notches++;
        }

        public void Save()
        {
            Saves++;
        }
    }
}
