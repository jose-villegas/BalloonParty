using System;
using BalloonParty.Localization;
using BalloonParty.Shared.Quality;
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

        /// <summary>One of the graphics buttons was pressed.</summary>
        IObservable<GraphicsQualityChoice> QualityChosen { get; }

        /// <summary>One of the language buttons was pressed.</summary>
        IObservable<LanguageChoice> LanguageChosen { get; }

        /// <summary>Restart level was pressed. Only the game's menu has the button.</summary>
        IObservable<Unit> RestartPressed { get; }

        /// <summary>Quit was pressed. Only the game's menu has the button.</summary>
        IObservable<Unit> QuitPressed { get; }

        /// <summary>Done, or a tap beside the menu.</summary>
        IObservable<Unit> Closed { get; }

        /// <summary>Opens the menu with its sliders at these levels, without reporting them as moved.</summary>
        void Show(float effects, float music);

        /// <summary>Marks the chosen graphics button, and names what Auto gives this device.</summary>
        void ShowQuality(GraphicsQualityChoice choice, GraphicsQuality detected);

        /// <summary>Marks the chosen language button, and names the language Auto gives this device.</summary>
        void ShowLanguage(LanguageChoice choice, Language detected);

        void Hide();
    }
}
