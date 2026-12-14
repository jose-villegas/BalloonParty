using BalloonParty.Configuration;
using BalloonParty.Configuration.Cinematics;

namespace BalloonParty.Shared.GameState
{
    internal class CinematicStateService : ICinematicState
    {
        private readonly ICinematicsSettings _settings;

        public bool IsPlaying => Cinematic.IsPlaying;

        public CinematicState Current => Cinematic.Current.Value;

        public CinematicStateService(ICinematicsSettings settings)
        {
            _settings = settings;
        }

        public bool Has(CinematicTraits trait)
        {
            return (_settings.EntryOf(Cinematic.Current.Value).Traits & trait) != 0;
        }
    }
}
