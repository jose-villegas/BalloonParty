using System.Collections;
using BalloonParty.Balloon.Model;
using BalloonParty.Projectile.Model;
using BalloonParty.Projectile.View;
using BalloonParty.Shared.Messages;
using BalloonParty.Slots.Grid;
using BalloonParty.Thrower;
using MessagePipe;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace BalloonParty.Tests.PlayMode
{
    /// <summary>
    ///     Fires the loaded projectile at a balloon and asserts the full flight → collision → pop →
    ///     score path — the real collider travel + OnTriggerEnter2D that EditMode can't drive. Firing is
    ///     ThrowerView-input-gated, so it captures the loaded model from `ProjectileLoadedMessage` and
    ///     launches it directly (`Direction`/`IsFree`, exactly what the thrower's fire does). It aims at a plain balloon
    ///     the ball can reach first, as a tough or plated one in the way deflects it, and waits for that one to go, as
    ///     the lines still coming add balloons meanwhile.
    /// </summary>
    public class ShotLoopPlayModeTests : PlayModeGameTest
    {
        [UnityTest]
        public IEnumerator FiredProjectile_PopsBalloonAndScores()
        {
            yield return LoadGameScene();

            var grid = Resolve<SlotGrid>();
            // A held ball rests on the spawn point, so the origin is where this one leaves from.
            var origin = Resolve<ThrowerOriginProvider>();

            // The thrower loads a projectile after its entrance animation (post scene-load), so this
            // subscription catches that load; the message carries the active model.
            IWriteableProjectileModel projectile = null;
            var loadedSub = Resolve<ISubscriber<ProjectileLoadedMessage>>()
                .Subscribe(msg => projectile = (IWriteableProjectileModel)msg.Model);
            yield return WaitUntil(() => projectile != null, message: "Thrower never loaded a projectile.");

            yield return FillAndSettle(grid);

            if (!TryFindOpenPlainBalloon(grid, origin.Origin, out var slot, out var target))
            {
                Assert.Inconclusive("No plain balloon in the open to shoot at.");
                yield break;
            }

            yield return WaitForColliderAt(grid, slot);

            var scored = false;
            var scoreSub = Resolve<ISubscriber<ScorePointsGroupMessage>>().Subscribe(_ => scored = true);

            // Launch straight at the target — the projectile view moves on IsFree; once free the thrower's
            // Tick leaves it alone (TryFire / reposition both early-return on IsFree).
            projectile.Direction = ((Vector2)grid.IndexToWorldPosition(slot) - origin.Origin).normalized;
            projectile.IsFree = true;

            yield return WaitUntil(() => !OnBoard(grid, target), message: "Fired projectile never popped its balloon.");
            yield return WaitUntil(() => scored, timeout: 3f, message: "The pop did not credit a score point.");

            loadedSub.Dispose();
            scoreSub.Dispose();
        }

        // The nearest plain balloon the ball, swept from the origin toward its centre, meets before any other.
        private static bool TryFindOpenPlainBalloon(SlotGrid grid, Vector2 origin, out Vector2Int slot,
            out IBalloonModel model)
        {
            slot = default;
            model = null;
            var radius = BallRadius();
            var balloons = 1 << LayerMask.NameToLayer("Balloons");
            var nearest = float.MaxValue;
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    var candidate = new Vector2Int(col, row);
                    if (grid.At(candidate) is not BalloonModel balloon || balloon.GetType() != typeof(BalloonModel))
                    {
                        continue;
                    }

                    var centre = (Vector2)grid.IndexToWorldPosition(candidate);
                    var distance = Vector2.Distance(origin, centre);
                    if (distance <= radius || distance >= nearest)
                    {
                        continue;
                    }

                    var met = Physics2D.CircleCast(origin, radius, (centre - origin) / distance, distance, balloons);
                    if (met.collider != null && Vector2.Distance(met.collider.transform.position, centre) < 0.25f)
                    {
                        nearest = distance;
                        slot = candidate;
                        model = balloon;
                    }
                }
            }

            return model != null;
        }

        private static float BallRadius()
        {
            var radius = 0f;
            foreach (var ball in Object.FindObjectsByType<ProjectileView>(FindObjectsInactive.Exclude))
            {
                radius = Mathf.Max(radius, ball.ContactRadius);
            }

            return radius;
        }

        private static bool OnBoard(SlotGrid grid, IBalloonModel model)
        {
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    if (ReferenceEquals(grid.At(new Vector2Int(col, row)), model))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
