using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Pause;
using UnityEngine;
using VContainer.Unity;

namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     The run's play time. It runs while navigation is on the game and nothing pauses it, in game time, so it
    ///     stops for the settings menu, the level-up and its cards, a card reveal, the level transition, the
    ///     cinematics and the game-over screen (and the ads there). A fresh run starts it at zero; a retry keeps
    ///     it; a resume takes it from the save, or from this launch's clock or the store when either is further
    ///     on, so neither Restart level nor closing the app mid-level takes back an attempt's time.
    /// </summary>
    internal sealed class RunClock : IRunClock, IRunResettable, ITickable
    {
        // Seconds of play between writes to the store: the most a kill mid-level can take back.
        private const double StoreInterval = 1d;

        private readonly INavigation _navigation;
        private readonly PauseService _pause;
        private readonly IRunSeed _seed;
        private readonly IRetryState _retryState;
        private readonly IRunClockStore _store;

        private double _seconds;
        private double _unstored;
        private bool _ranked = true;
        private int _runSeed;

        public double Seconds => _seconds;
        public bool Ranked => _ranked;

        // After RunSeed (Board + 10) holds the new or resumed run's seed, and while RetryTracker (Score + 10)
        // still says whether this reset is a retry or a resume.
        public int ResetOrder => RunResetOrder.Counters;

        public RunClock(
            INavigation navigation,
            PauseService pause,
            IRunSeed seed,
            IRetryState retryState,
            IRunClockStore store)
        {
            _navigation = navigation;
            _pause = pause;
            _seed = seed;
            _retryState = retryState;
            _store = store;
            _runSeed = seed.Value;
        }

        public void Tick()
        {
            Advance(Time.deltaTime);
        }

        public void ResetRun(int generation)
        {
            var resuming = _retryState.Resuming;
            if (resuming != null)
            {
                ResumeFrom(resuming);
                return;
            }

            if (_retryState.RetryLevel > 0)
            {
                return;
            }

            // The run left behind keeps its whole time in the store: the return to the launch screen resets the
            // run with its save kept, and Continue there takes the time back. The store is tagged with the seed,
            // so no other run takes it.
            if (_unstored > 0d)
            {
                _store.Write(_runSeed, _seconds);
            }

            _seconds = 0d;
            _unstored = 0d;
            _ranked = true;
            _runSeed = _seed.Value;
        }

        // Internal for tests: Time.deltaTime isn't injectable.
        internal void Advance(float deltaTime)
        {
            if (_navigation.Current.Value != NavigationState.Game || _pause.IsAnyPaused.Value)
            {
                return;
            }

            _seconds += deltaTime;
            _unstored += deltaTime;
            if (_unstored >= StoreInterval)
            {
                _unstored = 0d;
                _store.Write(_runSeed, _seconds);
            }
        }

        private void ResumeFrom(RunSnapshot snapshot)
        {
            var seconds = snapshot.RunSeconds;
            if (_runSeed == snapshot.Seed && _seconds > seconds)
            {
                seconds = _seconds;
            }

            if (_store.TryLoad(snapshot.Seed, out var stored) && stored > seconds)
            {
                seconds = stored;
            }

            _seconds = seconds;
            _unstored = 0d;
            _ranked = snapshot.Clocked;
            _runSeed = snapshot.Seed;
        }
    }
}
