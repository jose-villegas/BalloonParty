using System;
using UniRx;

namespace BalloonParty.Game
{
    internal interface ISettingsButtonView
    {
        /// <summary>The settings button was tapped, once its press has played.</summary>
        IObservable<Unit> Pressed { get; }
    }
}
