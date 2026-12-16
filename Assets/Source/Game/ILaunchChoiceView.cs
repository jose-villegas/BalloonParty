using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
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

        /// <summary>
        ///     Has the big balloon call <paramref name="ask" />, which plays the ad, on a press before
        ///     anything else: on false the screen stays as it was and <see cref="MainPressed" /> never comes.
        /// </summary>
        void AskForAd(Func<UniTask<bool>> ask);

        /// <summary>
        ///     Writes the ribbons: the big balloon's (Play or Continue), Start over's, Settings' and Scoreboard's. The big
        ///     one's line ends in the ad mark, with <paramref name="ad" /> as its word, unless that is null.
        /// </summary>
        void Write(string main, string ad, string startOver, string settings, string scoreboard);

        /// <summary>
        ///     Writes the week's best players on the Scoreboard balloon's lower ribbons, first place first; a place with
        ///     no name has no ribbon.
        /// </summary>
        void ShowTopScores(IReadOnlyList<string> names);
    }
}
