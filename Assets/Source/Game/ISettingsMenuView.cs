using System;
using System.Collections.Generic;
using BalloonParty.Shared.Quality;
using Shared.Localization;
using UniRx;

namespace BalloonParty.Game
{
    /// <summary>The settings menu as its controllers see it: the launch screen's, and the game's with the run's actions.</summary>
    internal interface ISettingsMenuView
    {
        /// <summary>The sound effects slider moved, to a level from 0 to 1.</summary>
        IObservable<float> EffectsChanged { get; }

        /// <summary>The music slider moved, to a level from 0 to 1.</summary>
        IObservable<float> MusicChanged { get; }

        /// <summary>The vibration slider moved, to a strength from 0 (off) to 1.</summary>
        IObservable<float> VibrationChanged { get; }

        /// <summary>One of the graphics buttons was pressed.</summary>
        IObservable<GraphicsQualityChoice> QualityChosen { get; }

        /// <summary>A row of the language list was picked: 0 is Auto, then each language as last shown.</summary>
        IObservable<int> LanguagePicked { get; }

        /// <summary>Restart level was pressed. Only the game's menu has the button.</summary>
        IObservable<Unit> RestartPressed { get; }

        /// <summary>Quit was pressed. Only the game's menu has the button.</summary>
        IObservable<Unit> QuitPressed { get; }

        /// <summary>Done, or a tap beside the menu.</summary>
        IObservable<Unit> Closed { get; }

        /// <summary>Opens the menu with its sliders at these levels, without reporting them as moved.</summary>
        void Show(float effects, float music);

        /// <summary>Sets the vibration slider without reporting it as moved, and hides it where the device can't vibrate.</summary>
        void ShowVibration(float level, bool supported);

        /// <summary>Marks the chosen graphics button, and names what Auto gives this device.</summary>
        void ShowQuality(GraphicsQualityChoice choice, GraphicsQuality detected);

        /// <summary>
        ///     Shows the chosen language's name, or for Auto (null) the language Auto gives this device, and lists Auto
        ///     and these languages to pick from, the choice marked.
        /// </summary>
        void ShowLanguages(IReadOnlyList<Language> languages, Language choice, Language detected);

        void Hide();
    }
}
