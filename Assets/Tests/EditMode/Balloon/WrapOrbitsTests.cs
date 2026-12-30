using System.Linq;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Reward;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Palette;
using BalloonParty.Shared;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Grid;
using NSubstitute;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BalloonParty.Tests.Balloon
{
    public class WrapOrbitsTests
    {
        private SlotGrid _grid;
        private WrapOrbits _orbits;

        [SetUp]
        public void SetUp()
        {
            var config = Substitute.For<ISlotGridConfig>();
            config.SlotsSize.Returns(new Vector2Int(6, 11));
            config.SlotSeparation.Returns(new Vector2(0.375f, 0.65f));
            _grid = new SlotGrid(config, new BalancePathHolder());
            _orbits = new WrapOrbits(_grid, new LuckyWrapSettings());
        }

        [Test]
        public void RequiresWrappedSettledNeighboursOfTheSameCurrentColour()
        {
            Place(Vector2Int.zero);
            var other = Place(Vector2Int.right, "Blue", WrapTier.None);
            Assert.IsEmpty(_orbits.Sample(0));
            other.TryWrap(WrapTier.Gold, 7);
            Assert.IsEmpty(_orbits.Sample(0));
            other.Color.Value = "Red";
            Assert.IsNotEmpty(_orbits.Sample(0));
            other.IsStable.Value = false;
            Assert.IsEmpty(_orbits.Sample(0));
            other.IsStable.Value = true;
            other.Color.Value = GamePalette.RainbowColorId;
            Assert.IsEmpty(_orbits.Sample(0));
            Place(new Vector2Int(1, 1), GamePalette.RainbowColorId);
            Assert.IsNotEmpty(_orbits.Sample(0));
            _grid.Remove(Vector2Int.right);
            Assert.IsEmpty(_orbits.Sample(0));
        }

        [Test]
        public void ABridgeCombinesBothMetalsAndRepaintingItSeparatesThemAgain()
        {
            Place(new Vector2Int(0, 0));
            Place(new Vector2Int(1, 0));
            var bridge = Place(new Vector2Int(2, 0));
            Place(new Vector2Int(3, 0), tier: WrapTier.Gold);
            Place(new Vector2Int(4, 0), tier: WrapTier.Gold);
            var middle = _grid.IndexToWorldPosition(new Vector2Int(2, 0)).x;
            var crossed = false;
            for (var i = 0; i < 80; i++)
            {
                var slivers = _orbits.Sample(i / 60.0);
                Assert.That(slivers.Count(p => p.Gold), Is.EqualTo(Mathf.RoundToInt(slivers.Count * 0.4f)));
                crossed |= slivers.Any(p => p.Gold && p.Center.x < middle);
            }

            Assert.IsTrue(crossed);
            bridge.Color.Value = "Blue";
            var split = _orbits.Sample(0);
            Assert.IsTrue(split.Any(p => p.Gold));
            Assert.IsTrue(split.Any(p => !p.Gold));
            Assert.IsTrue(split.All(p => p.Gold == (p.Center.x > middle)));
        }

        [Test]
        public void OuterPathSkipsHolesButCountsFoilInsideTheGroup()
        {
            var center = new Vector2Int(2, 5);
            Vector2 origin = _grid.IndexToWorldPosition(center);
            for (var side = 0; side < HexCoordinates.Directions; side++)
            {
                Place(HexCoordinates.Step(center, side));
            }

            var ring = _orbits.Sample(0).ToArray();
            Assert.IsNotEmpty(ring);
            Assert.IsFalse(ring.Any(p => p.Gold));
            var inner = Place(center, tier: WrapTier.Gold);
            inner.TryWrap(WrapTier.Silver, 3);
            var full = _orbits.Sample(0);
            Assert.AreEqual(1, full.Count(p => p.Gold));
            Assert.Greater(full.Count, ring.Length);
            Assert.AreEqual(ring[0].Center, full[0].Center);
            for (var i = 0; i < 120; i++)
            {
                Assert.Greater(Vector2.Distance(_orbits.Sample(i / 60.0)[0].Center, origin), 0.8f);
            }
        }

        [Test]
        public void IntersectionHasTheSameHeightOnBothShellsAndClipsBuriedArcs()
        {
            var a = new Vector2(0.1f, 0.2f);
            var b = new Vector2(0.6f, 0.5f);
            Assert.IsTrue(WrapIntersection.TryCreate(a, 0.42f, b, 0.36f, out var ring));
            for (var i = 0; i < 80; i++)
            {
                var point = ring.Point(i * Mathf.PI / 40f);
                Assert.AreEqual(0.42f, Vector3.Distance(a, point), 0.00001f);
                Assert.AreEqual(0.36f, Vector3.Distance(b, point), 0.00001f);
            }

            ring.Clip(ring.Point(0), ring.Radius);
            Assert.AreEqual(0f, ring.Coverage(Mathf.PI * 0.25f));
            Assert.Greater(ring.Coverage(Mathf.PI * 0.75f), 0.9f);
            ring.Clip(ring.Center, 1f);
            Assert.IsFalse(ring.Visible);
            Assert.IsFalse(WrapIntersection.TryCreate(a, 0.4f, a, 0.4f, out _));
            Assert.IsFalse(WrapIntersection.TryCreate(a, 0.2f, b, 0.2f, out _));
            Assert.IsFalse(WrapIntersection.TryCreate(a, 1f, b, 0.2f, out _));
        }

        [Test]
        public void CreaseCurlsAndWispsFollowTheSameIntersectionAcrossMovingSlots()
        {
            var left = Substitute.For<ISlotActorView>();
            var right = Substitute.For<ISlotActorView>();
            left.HasActiveCollider.Returns(true);
            right.HasActiveCollider.Returns(true);
            left.ContactRadius.Returns(0.3125f);
            right.ContactRadius.Returns(0.3125f);
            left.ContactCenter.Returns(Vector3.zero);
            Place(Vector2Int.zero, view: left);
            var moving = Place(new Vector2Int(4, 5), tier: WrapTier.Gold, view: right);
            moving.IsStable.Value = false;
            var radius = 0.3125f + new LuckyWrapSettings().ShellPadding * 0.75f;
            var curls = 0;
            var wisps = 0;
            for (var frame = 0; frame <= 240; frame++)
            {
                var x = (frame - 120) / 120f;
                right.ContactCenter.Returns(new Vector3(x, 0f));
                Assert.IsEmpty(_orbits.Sample(frame / 60.0));
                if (Mathf.Abs(x) >= 0.75f * 1.12f || x == 0f)
                {
                    Assert.IsEmpty(_orbits.CreaseFoil);
                    Assert.IsEmpty(_orbits.Wisps);
                    continue;
                }

                var ringRadius = Mathf.Sqrt(radius * radius - x * x * 0.25f);
                foreach (var piece in _orbits.CreaseFoil.Concat(_orbits.Wisps))
                {
                    var height = piece.Depth * ringRadius;
                    Assert.AreEqual(ringRadius * ringRadius, piece.Center.y * piece.Center.y + height * height, 0.0001f);
                    Assert.AreEqual(x * 0.5f + Mathf.Sign(x) * 0.14f * height, piece.Center.x, 0.0001f);
                }

                curls += _orbits.CreaseFoil.Count(p => p.Opacity > 0.5f);
                wisps += _orbits.Wisps.Count(p => p.Opacity > 0.5f);
            }

            Assert.Greater(curls, 0);
            Assert.Greater(wisps, 0);
        }

        [Test]
        public void VisibleCreaseReachesTheRimAboveAndBelowAPair()
        {
            Place(Vector2Int.zero);
            Place(Vector2Int.right);
            var y = _grid.IndexToWorldPosition(Vector2Int.zero).y;
            var above = false;
            var below = false;
            var curlAbove = false;
            var curlBelow = false;
            for (var frame = 0; frame < 240; frame++)
            {
                _orbits.Sample(frame / 120.0);
                foreach (var point in _orbits.Wisps)
                {
                    if (point.Lift == 0f || point.Opacity < 0.3f || Mathf.Abs(point.Center.y - y) < 0.36f)
                    {
                        continue;
                    }

                    if (_orbits.Wisps.Any(rim => rim.Lift == 0f && rim.Opacity > 0.3f
                        && Vector2.Distance(rim.Center, point.Center) < 0.045f))
                    {
                        above |= point.Center.y > y;
                        below |= point.Center.y < y;
                    }
                }

                curlAbove |= _orbits.CreaseFoil.Any(p => p.Opacity > 0.3f && p.Center.y > y + 0.36f);
                curlBelow |= _orbits.CreaseFoil.Any(p => p.Opacity > 0.3f && p.Center.y < y - 0.36f);
            }

            Assert.IsTrue(above && below, "The crease should meet visible sections of both rim wisps.");
            Assert.IsTrue(curlAbove && curlBelow, "The smaller curls should follow the full height of the crease.");
        }

        [Test]
        public void SameCurlFliesOverThreeCrownsInFrontThenRoundsTheTip()
        {
            for (var x = 0; x < 3; x++)
            {
                Place(new Vector2Int(x, 0));
            }

            var previous = _orbits.Sample(0).Last();
            var target = 0;
            var passes = 0;
            for (var frame = 1; frame <= 360; frame++)
            {
                var piece = _orbits.Sample(frame / 120.0).Last();
                Assert.Less(Vector2.Distance(previous.Center, piece.Center), 0.1f);
                previous = piece;
                if (target == 3)
                {
                    if (piece.Lift == 0f)
                    {
                        target = 0;
                        passes++;
                    }

                    continue;
                }

                Vector2 crown = _grid.IndexToWorldPosition(new Vector2Int(target, 0));
                if (Vector2.Distance(piece.Center, crown) < 0.15f)
                {
                    Assert.Greater(piece.Depth, 0.85f);
                    Assert.Greater(piece.Lift, 0.75f);
                    target++;
                }
            }

            Assert.GreaterOrEqual(passes, 2);
        }

        [Test]
        public void EveryFaceInABranchedGroupGetsFrequentForegroundPassesEvenAfterALongIdle()
        {
            var slots = new[]
            {
                new Vector2Int(2, 1), new Vector2Int(0, 2), new Vector2Int(1, 2), new Vector2Int(2, 2),
                new Vector2Int(3, 2), new Vector2Int(4, 2), new Vector2Int(1, 3), new Vector2Int(2, 3),
                new Vector2Int(3, 3), new Vector2Int(4, 3), new Vector2Int(2, 4), new Vector2Int(5, 4)
            };
            foreach (var slot in slots)
            {
                Place(slot);
            }

            var lastVisit = new int[slots.Length];
            for (var frame = 1; frame <= 180; frame++)
            {
                var pieces = _orbits.Sample(3600.0 + frame / 60.0);
                for (var i = 0; i < slots.Length; i++)
                {
                    Vector2 center = _grid.IndexToWorldPosition(slots[i]);
                    if (pieces.Any(p => p.Depth > 0.8f && Vector2.Distance(p.Center, center) < 0.17f))
                    {
                        lastVisit[i] = frame;
                    }

                    Assert.Less(frame - lastVisit[i], 60, $"No foreground pass for {slots[i]} in the past second");
                }
            }
        }

        [Test]
        public void PollenFollowsEachMetalAndClearsWithTheGroup()
        {
            Place(Vector2Int.zero);
            Place(Vector2Int.right, tier: WrapTier.Gold);
            var slivers = _orbits.Sample(0);
            var perGap = new LuckyWrapSettings().SpecksPerGap;
            Assert.AreEqual(slivers.Count * perGap, _orbits.Specks.Count);
            for (var i = 0; i < _orbits.Specks.Count; i++)
            {
                var speck = _orbits.Specks[i];
                Assert.AreEqual(slivers[i / perGap].Gold, speck.Gold);
                Assert.AreEqual(WrapOrbits.Sliver.PollenTile, speck.Variant);
                Assert.Less(slivers[i / perGap].Variant, speck.Variant);
            }

            var initial = _orbits.Specks[0];
            _orbits.Sample(0.17);
            Assert.AreNotEqual(initial.Opacity, _orbits.Specks[0].Opacity);
            Assert.AreNotEqual(initial.Center, _orbits.Specks[0].Center);
            _grid.Remove(Vector2Int.zero);
            _orbits.Sample(0.2);
            Assert.IsEmpty(_orbits.Specks);
        }

        [Test]
        public void OnlyPollenStretchesWithMotionAndTheRewardCapLimitsTheStreak()
        {
            Place(Vector2Int.zero);
            Place(Vector2Int.right, tier: WrapTier.Gold);
            var settings = new LuckyWrapSettings();
            var shortened = false;
            var capped = false;
            for (var frame = 0; frame < 60; frame++)
            {
                var pieces = _orbits.Sample(frame / 60.0);
                Assert.IsTrue(pieces.All(p => p.Trail == 0f));
                Assert.AreEqual(pieces.Count * settings.SpecksPerGap, _orbits.Specks.Count);
                foreach (var grain in _orbits.Specks)
                {
                    Assert.That(grain.Trail, Is.InRange(0f, settings.SpeckTrailMax));
                    shortened |= grain.Trail > 0f && grain.Trail < settings.SpeckTrailMax;
                    capped |= grain.Trail == settings.SpeckTrailMax;
                }
            }

            Assert.IsTrue(shortened);
            Assert.IsTrue(capped);
        }

        [Test]
        public void WispsRevealTheSameCurveAsTheWindowSlidesPastTheSeam()
        {
            Place(Vector2Int.zero);
            Place(Vector2Int.right, tier: WrapTier.Gold);
            var settings = new LuckyWrapSettings();
            const int samples = WrapOrbits.WispSamples;
            _orbits.Sample(0);
            var initial = _orbits.Wisps.ToArray();
            Assert.IsTrue(initial.Any(p => p.Gold));
            Assert.IsTrue(initial.Any(p => !p.Gold));
            Assert.AreEqual(0, initial.Length % samples);
            for (var start = 0; start < initial.Length; start += samples)
            {
                Assert.AreEqual(0f, initial[start].Opacity);
                Assert.AreEqual(0f, initial[start + samples - 1].Opacity);
                if (initial[start].Lift > 0f)
                {
                    // Inside the group, the join also clips the visible part of the window.
                    continue;
                }

                Assert.Greater(initial[start + samples / 2].Opacity, 0f);
                for (var i = 0; i < samples; i++)
                {
                    var point = initial[start + i];
                    Assert.AreEqual(initial[start].Gold, point.Gold);
                    Assert.AreEqual(initial[start + samples - 1 - i].Opacity, point.Opacity, 0.0001f);
                }
            }

            // After a quarter of the window has passed, the overlapping portion has the
            // same projected position and depth. Only its visibility along the curve changes.
            _orbits.Sample(settings.WispLength / (4.0 * settings.WispSpeed));
            const int shift = (samples - 1) / 4;
            for (var i = 0; i < samples - shift; i++)
            {
                var now = _orbits.Wisps[i];
                Assert.Less(Vector2.Distance(initial[i + shift].Center, now.Center), 0.0001f);
                Assert.AreEqual(initial[i + shift].Depth, now.Depth, 0.0001f);
            }

            Assert.Less(_orbits.Wisps[0].Opacity, initial[shift].Opacity);
            _grid.Remove(Vector2Int.right);
            _orbits.Sample(1);
            Assert.IsEmpty(_orbits.Wisps);
        }

        [Test]
        public void BothMetalsSweepAllSixCreasesOfAnEnclosedBalloon()
        {
            var center = new Vector2Int(2, 5);
            Place(center, tier: WrapTier.Gold);
            Vector2 origin = _grid.IndexToWorldPosition(center);
            var joins = new Vector2[HexCoordinates.Directions];
            var silver = new bool[joins.Length];
            var gold = new bool[joins.Length];
            for (var i = 0; i < joins.Length; i++)
            {
                var other = HexCoordinates.Step(center, i);
                Place(other);
                joins[i] = (origin + (Vector2)_grid.IndexToWorldPosition(other)) * 0.5f;
            }

            for (var frame = 0; frame < 60; frame++)
            {
                _orbits.Sample(frame / 60.0);
                foreach (var point in _orbits.Wisps)
                {
                    if (point.Lift == 0f || point.Opacity < 0.6f)
                    {
                        continue;
                    }

                    // The exposed ends reach the silhouette. Only the middle of a join
                    // should be close to the frontmost point of its intersection circle.
                    Assert.Greater(point.Depth, 0f);
                    for (var i = 0; i < joins.Length; i++)
                    {
                        if (Vector2.Distance(joins[i], point.Center) < 0.07f)
                        {
                            Assert.Greater(point.Depth, 0.95f);
                            gold[i] |= point.Gold;
                            silver[i] |= !point.Gold;
                        }
                    }
                }
            }

            Assert.IsTrue(gold.All(seen => seen));
            Assert.IsTrue(silver.All(seen => seen));
        }

        [Test]
        public void SliverCirclesTheLocalAxisWhileRacingContinuouslyAroundAPair()
        {
            Place(Vector2Int.zero);
            Place(Vector2Int.right);
            var slivers = _orbits.Sample(0);
            Assert.That(slivers.Count, Is.InRange(2, 4));
            var first = slivers[0];
            var previous = first;
            var distance = 0f;
            var nearest = -1f;
            var farthest = 1f;
            for (var i = 1; i <= 120; i++)
            {
                var next = _orbits.Sample(i / 120.0)[0];
                var step = Vector2.Distance(previous.Center, next.Center);
                Assert.Less(step, 0.1f);
                Assert.Greater(Vector2.Dot(previous.Direction, next.Direction), 0.75f);
                distance += step;
                nearest = Mathf.Max(nearest, next.Depth);
                farthest = Mathf.Min(farthest, next.Depth);
                previous = next;
            }

            Assert.Greater(distance, 4f);
            Assert.Greater(nearest, 0.95f);
            Assert.Less(farthest, -0.95f);
        }

        [Test]
        public void ShippedSliversUseTheSceneLitDisturbanceMaterial()
        {
            var settings = AssetDatabase.LoadAssetAtPath<BalloonsConfiguration>(
                "Assets/Configuration/BalloonsConfiguration.asset").LuckyWrap;
            Assert.AreEqual("BalloonParty/Particle/SceneLit", settings.Slivers.shader.name);
            Assert.IsTrue(settings.Slivers.IsKeywordEnabled("_LOOSE_FOIL"));
            Assert.AreEqual("slivers", settings.Slivers.mainTexture.name);
        }

        private BalloonModel Place(Vector2Int slot, string color = "Red", WrapTier tier = WrapTier.Silver,
            ISlotActorView view = null)
        {
            var model = new BalloonModel();
            model.Color.Value = color;
            model.TryWrap(tier, tier == WrapTier.Gold ? 7 : 3);
            _grid.Place(model, view, slot);
            return model;
        }
    }
}
