using System.Linq;
using BalloonParty.Balloon.Type;
using BalloonParty.Configuration.Items;
using BalloonParty.Configuration.Level;
using BalloonParty.Slots.Actor.Archetype;
using NUnit.Framework;
using UnityEditor;

namespace BalloonParty.Tests.Configuration
{
    /// <summary>
    ///     Pins the shipped early game by loading the real <c>LevelPacingConfiguration.asset</c>: what levels 1-3
    ///     bring, and that the first ten show the sky, the meadow, a bonus level and the water in every run. A
    ///     tuning edit that changes the opening fails here rather than in a playtest.
    /// </summary>
    [TestFixture]
    public class ShippedEarlyLevelsTests
    {
        private const string AssetPath = "Assets/Configuration/LevelPacingConfiguration.asset";

        private LevelPacingConfiguration _config;
        private ILevelPacingConfiguration _pacing;

        // The loaded asset is shared, so it's read only and never destroyed.
        [SetUp]
        public void SetUp()
        {
            _config = AssetDatabase.LoadAssetAtPath<LevelPacingConfiguration>(AssetPath);
            Assert.IsNotNull(_config, $"{AssetPath} should load");
            _pacing = _config;
        }

        [Test]
        public void ShippedCatalogue_ValidatesClean()
        {
            CollectionAssert.IsEmpty(_config.Generation.Validate(_config.name));
        }

        // Unbreakables come from the formation catalog's calls alone, and a dealt one stands outside every
        // formation until the next reshape, so no level, debug preset or generated, may deal it.
        [Test]
        public void NoDebugPreset_AndNoCataloguePiece_DealsTheUnbreakable()
        {
            foreach (var preset in _pacing.DebugPresets)
            {
                var weights = preset.Parameters?.BalloonWeights;
                Assert.IsTrue(
                    weights == null || weights.All(w => w.Type != BalloonType.Unbreakable),
                    $"the preset from level {preset.FromLevel} deals the unbreakable");
            }

            Assert.IsFalse(_config.Generation.Balloons.Any(piece => piece.Type == BalloonType.Unbreakable),
                "the generator's catalogue lists the unbreakable");
        }

        [Test]
        public void ShippedCatalogue_GeneratesLevelsOneToFifty()
        {
            for (var level = 1; level <= 50; level++)
            {
                var parameters = _pacing.ParametersForLevel(level, 0);
                Assert.IsTrue(parameters.BalloonWeights.Any(w => w.Weight > 0f), $"level {level} has a balloon");
            }
        }

        [Test]
        public void LevelOne_IsOneColourOnAnEightLineBoard()
        {
            var level = _pacing.ParametersForLevel(1, 0);

            Assert.AreEqual(1, _pacing.ColorsForLevel(1));
            Assert.AreEqual(0b1, level.AllowedColorsMask);
            Assert.AreEqual(8, level.BoardLines);
        }

        [Test]
        public void LevelOne_HasSimpleAndToughBalloons_AndNothingElse()
        {
            var level = _pacing.ParametersForLevel(1, 0);

            CollectionAssert.AreEquivalent(
                new[] { BalloonType.Simple, BalloonType.Tough },
                level.BalloonWeights.Select(w => w.Type));
        }

        [Test]
        public void LevelOne_ShieldIsTheOnlyItem_WithTwoGuaranteed()
        {
            var level = _pacing.ParametersForLevel(1, 0);

            var shield = level.ItemWeights.Single();
            Assert.AreEqual(ItemType.Shield, shield.Type);
            Assert.AreEqual(2, shield.GuaranteedInitialCount);
            Assert.GreaterOrEqual(shield.MaximumAllowedOverride, 2, "the cap must leave room for the guarantee");
        }

        [Test]
        public void LevelOne_HasNoGridActors()
        {
            Assert.IsEmpty(_pacing.ParametersForLevel(1, 0).GridActorGates);
        }

        [Test]
        public void LevelOne_IsTheSameEveryTime()
        {
            var a = _pacing.ParametersForLevel(1, 0);
            var b = _pacing.ParametersForLevel(1, 0);

            CollectionAssert.AreEqual(a.BalloonWeights.Select(w => (w.Type, w.Weight)), b.BalloonWeights.Select(w => (w.Type, w.Weight)));
        }

        [Test]
        public void LevelTwo_IntroducesRainbowBalloonsAndPaint_OnTwoColours()
        {
            var level = _pacing.ParametersForLevel(2, 0);

            Assert.AreEqual(0b11, level.AllowedColorsMask);
            Assert.AreEqual(5, level.BoardLines);
            Assert.IsTrue(level.BalloonWeights.Any(w => w.Type == BalloonType.Rainbow));
            Assert.IsTrue(level.ItemWeights.Any(w => w.Type == ItemType.Paint));
            Assert.AreEqual(0, level.ItemWeights.Single(w => w.Type == ItemType.Shield).GuaranteedInitialCount,
                "the shield's 2 is a level-1 introduction only");
        }

        [Test]
        public void LevelTwo_GuaranteesOnePaint()
        {
            var paint = _pacing.ParametersForLevel(2, 0).ItemWeights.Single(w => w.Type == ItemType.Paint);

            Assert.AreEqual(1, paint.GuaranteedInitialCount);
        }

        [Test]
        public void LevelThree_IntroducesBombWithOneGuaranteed_AndPuffs()
        {
            var level = _pacing.ParametersForLevel(3, 0);

            Assert.AreEqual(1, level.ItemWeights.Single(w => w.Type == ItemType.Bomb).GuaranteedInitialCount);
            Assert.IsTrue(level.GridActorGates.Any(g => g.Type == GridActorType.Puff));
        }

        [Test]
        public void TheFirstTenLevels_ShowSkyMeadowBonusAndWater([Values(0, 1, 7, 98765)] int runSeed)
        {
            var expected = new[]
            {
                ScenarioKind.Sky, ScenarioKind.Sky, ScenarioKind.Sky,
                ScenarioKind.Ground, ScenarioKind.Ground, ScenarioKind.Ground,
                ScenarioKind.Paper,
                ScenarioKind.Water, ScenarioKind.Water, ScenarioKind.Water,
            };

            for (var level = 1; level <= expected.Length; level++)
            {
                Assert.AreEqual(expected[level - 1], _pacing.BackdropForLevel(level, runSeed), $"level {level}");
            }
        }

        [Test]
        public void TheMeadowBringsBushes_FromItsFirstLevel()
        {
            Assert.IsTrue(_pacing.ParametersForLevel(4, 0).GridActorGates.Any(g => g.Type == GridActorType.Bush));
        }

        // Tough and Tougher stay off the meadow and the water, so Tougher arrives on the sky after the first water.
        [Test]
        public void TougherArrives_OnTheSkyAfterTheFirstWater()
        {
            var firstSky = 8;
            while (_pacing.ScenarioForLevel(firstSky, 0) != ScenarioKind.Sky)
            {
                firstSky++;
            }

            for (var level = 1; level < firstSky; level++)
            {
                Assert.IsFalse(_pacing.ParametersForLevel(level, 0).BalloonWeights.Any(w => w.Type == BalloonType.Tougher),
                    $"level {level}");
            }

            Assert.IsTrue(_pacing.ParametersForLevel(firstSky, 0).BalloonWeights.Any(w => w.Type == BalloonType.Tougher),
                $"level {firstSky}");
        }

        [Test]
        public void ShippedBushes_GrowOnlyOnGroundLevels()
        {
            var meadows = 0;
            for (var level = 1; level <= 120; level++)
            {
                var hasBushes = _pacing.ParametersForLevel(level, 0).GridActorGates.Any(g => g.Type == GridActorType.Bush);
                if (_pacing.ScenarioForLevel(level, 0) == ScenarioKind.Sky)
                {
                    Assert.IsFalse(hasBushes, $"sky level {level} has bushes");
                }
                else if (hasBushes)
                {
                    meadows++;
                }
            }

            Assert.That(meadows, Is.GreaterThan(0), "some meadow has bushes");
        }
    }
}
