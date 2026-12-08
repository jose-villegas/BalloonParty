using System;
using BalloonParty.Shared.Quality;
using UniRx;

namespace BalloonParty.Game
{
    /// <summary>The launch screen's settings menu as <see cref="LaunchSettingsController" /> sees it.</summary>
    internal interface ILaunchSettingsView
    {
        /// <summary>The sound effects slider moved, to a level from 0 to 1.</summary>
        IObservable<float> EffectsChanged { get; }

        /// <summary>The music slider moved, to a level from 0 to 1.</summary>
        IObservable<float> MusicChanged { get; }

        /// <summary>One of the graphics buttons was pressed.</summary>
        IObservable<GraphicsQualityChoice> QualityChosen { get; }

        /// <summary>Done, or a tap beside the menu.</summary>
        IObservable<Unit> Closed { get; }

        /// <summary>Opens the menu with its sliders at these levels, without reporting them as moved.</summary>
        void Show(float effects, float music);

        /// <summary>Marks the chosen graphics button, and names what Auto gives this device.</summary>
        void ShowQuality(GraphicsQualityChoice choice, GraphicsQuality detected);

        void Hide();
    }
}
