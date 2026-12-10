using System;
using UniRx;

namespace BalloonParty.Game
{
    /// <summary>The launch screen's balloons as <see cref="LaunchChoiceController" /> sees them.</summary>
    internal interface ILaunchChoiceView
    {
        /// <summary>The big balloon, or its banner, pressed.</summary>
        IObservable<Unit> MainPressed { get; }

        /// <summary>The small Start over balloon, or its banner, pressed.</summary>
        IObservable<Unit> StartOverPressed { get; }

        /// <summary>The Settings balloon, or its banner, pressed.</summary>
        IObservable<Unit> SettingsPressed { get; }

        /// <summary>The Scoreboard balloon, or its banner, pressed.</summary>
        IObservable<Unit> ScoreboardPressed { get; }

        /// <summary>
        ///     Sets the screen for whether a run is saved: the big balloon says Continue and Start over shows, or the
        ///     big balloon says Play alone.
        /// </summary>
        void Offer(bool saved);

        /// <summary>Writes the ribbons: the big balloon's (Play or Continue), Start over's, Settings' and Scoreboard's.</summary>
        void Write(string main, string startOver, string settings, string scoreboard);
    }
}
