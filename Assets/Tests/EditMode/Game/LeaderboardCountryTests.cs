using System.Collections.Generic;
using BalloonParty.Configuration.Leaderboard;
using BalloonParty.Game.Leaderboard;
using NUnit.Framework;

namespace BalloonParty.Tests.Game
{
    /// <summary>
    ///     The country boards: which country the phone says it is in, which boards a build sends to and their ids, and
    ///     the unsent scores kept for each board.
    /// </summary>
    [TestFixture]
    public class LeaderboardCountryTests
    {
        [TestCase("br", "us", "fr-FR", "BR")]
        [TestCase("", "us", "fr-FR", "US")]
        [TestCase(null, null, "pt-BR", "BR")]
        [TestCase(null, null, "zh-Hant-TW", "TW")]
        [TestCase(null, null, "en_GB", "GB")]
        [TestCase(null, null, "en", "")]
        [TestCase("", "", "", "")]
        [TestCase("310", null, "es-419", "")]
        public void TheCountry_IsTheSimsElseTheNetworksElseTheLocalesRegion(string sim, string network, string locale,
            string country)
        {
            Assert.That(DeviceCountry.CountryOf(sim, network, locale), Is.EqualTo(country));
        }

        [Test]
        public void ACountryListedWithAnId_HasABoard_AndSendsToIt()
        {
            var settings = new Settings("live", "test", ("BR", "brazil"));

            Assert.That(LeaderboardBoards.HasCountryBoard(settings, LeaderboardBoard.Live, "BR"), Is.True);
            Assert.That(LeaderboardBoards.IdIn(settings, LeaderboardTarget.In(LeaderboardBoard.Live, "BR")),
                Is.EqualTo("brazil"));
            Assert.That(LeaderboardBoards.IdIn(settings, LeaderboardTarget.World(LeaderboardBoard.Live)),
                Is.EqualTo("live"));
        }

        [Test]
        public void ACountryListedWithoutAnId_HasNoLiveBoard_ButATestOne()
        {
            var settings = new Settings("live", "test", ("BR", ""));

            Assert.That(LeaderboardBoards.HasCountryBoard(settings, LeaderboardBoard.Live, "BR"), Is.False);
            Assert.That(LeaderboardBoards.HasCountryBoard(settings, LeaderboardBoard.Test, "BR"), Is.True);
        }

        [Test]
        public void ACountryNotListed_HasNoBoard()
        {
            var settings = new Settings("live", "test", ("BR", "brazil"));

            Assert.That(LeaderboardBoards.HasCountryBoard(settings, LeaderboardBoard.Live, "US"), Is.False);
            Assert.That(LeaderboardBoards.HasCountryBoard(settings, LeaderboardBoard.Test, "US"), Is.False);
            Assert.That(LeaderboardBoards.HasCountryBoard(settings, LeaderboardBoard.Live, ""), Is.False);
        }

        [Test]
        public void ABuildWithCheats_SendsItsCountryScoresToTheTestBoard()
        {
            var settings = new Settings("live", "test", ("BR", "brazil"));

            Assert.That(LeaderboardBoards.IdIn(settings, LeaderboardTarget.In(LeaderboardBoard.Test, "BR")),
                Is.EqualTo("test"));
        }

        [Test]
        public void TheTargets_AreTheWorldsThenTheCountrysWhenItHasABoard()
        {
            var settings = new Settings("live", "test", ("BR", "brazil"));

            var inBrazil = LeaderboardTargets.For(settings, LeaderboardBoard.Live, "BR");
            var inFrance = LeaderboardTargets.For(settings, LeaderboardBoard.Live, "FR");

            Assert.That(inBrazil.All, Is.EqualTo(new[]
            {
                LeaderboardTarget.World(LeaderboardBoard.Live), LeaderboardTarget.In(LeaderboardBoard.Live, "BR"),
            }));
            Assert.That(inFrance.HasCountry, Is.False);
            Assert.That(inFrance.All, Is.EqualTo(new[] { LeaderboardTarget.World(LeaderboardBoard.Live) }));
        }

        [Test]
        public void KeptScores_ReadBackAsWritten_EachForItsBoard()
        {
            var kept = new Dictionary<LeaderboardTarget, long>
            {
                [LeaderboardTarget.World(LeaderboardBoard.Live)] = 700000123L,
                [LeaderboardTarget.In(LeaderboardBoard.Live, "BR")] = 600000456L,
            };

            var read = PlayerPrefsUnsentScoreStore.Parse(PlayerPrefsUnsentScoreStore.Format(kept));

            Assert.That(read, Is.EquivalentTo(kept));
        }

        [Test]
        public void AScoreKeptBeforeCountryBoards_ReadsAsTheWorldsBoard()
        {
            var read = PlayerPrefsUnsentScoreStore.Parse("Test:500000789");

            Assert.That(read, Is.EquivalentTo(new Dictionary<LeaderboardTarget, long>
            {
                [LeaderboardTarget.World(LeaderboardBoard.Test)] = 500000789L,
            }));
        }

        [Test]
        public void AnEntryThatDoesntRead_IsSkipped()
        {
            var read = PlayerPrefsUnsentScoreStore.Parse("Gold:1;Live/BR:x;Live:42;");

            Assert.That(read, Is.EquivalentTo(new Dictionary<LeaderboardTarget, long>
            {
                [LeaderboardTarget.World(LeaderboardBoard.Live)] = 42L,
            }));
        }

        private sealed class Settings : ILeaderboardSettings
        {
            private readonly Dictionary<string, string> _countries = new();

            public string LiveBoardId { get; }
            public string TestBoardId { get; }

            internal Settings(string live, string test, params (string Country, string Id)[] countries)
            {
                LiveBoardId = live;
                TestBoardId = test;
                foreach (var (country, id) in countries)
                {
                    _countries[country] = id;
                }
            }

            public bool TryGetCountryBoard(string country, out string boardId)
            {
                return _countries.TryGetValue(country, out boardId);
            }
        }
    }
}
