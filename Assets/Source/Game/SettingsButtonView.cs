using System;
using UniRx;
using UnityEngine;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The cog on the score bar's right end, in the settings balloon's vermilion, that opens the settings menu in
    ///     play (<see cref="GameSettingsController" />). Its press plays through a <c>ScaleDownButton</c> whose On
    ///     Scale Complete calls <see cref="Press" />.
    /// </summary>
    public class SettingsButtonView : MonoBehaviour, ISettingsButtonView
    {
        private readonly Subject<Unit> _pressed = new();

        IObservable<Unit> ISettingsButtonView.Pressed => _pressed;

        private void OnDestroy()
        {
            _pressed.Dispose();
        }

        public void Press()
        {
            _pressed.OnNext(Unit.Default);
        }
    }
}
