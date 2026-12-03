using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnholyTrinity.Pickups;
using UnityEngine;

namespace UnholyTrinity.Hex.Tests
{
    public class HexMapTests
    {
        [Test]
        public void OffMapAndWalls_AreNotWalkable_AndBlockShots()
        {
            var map = new HexMap();
            map.SetTile(HexTile.Floor(HexCoord.Zero));
            map.SetTile(HexTile.Wall(new HexCoord(1, 0)));

            Assert.IsTrue(map.IsWalkable(HexCoord.Zero));
            Assert.IsFalse(map.IsWalkable(new HexCoord(1, 0)));
            Assert.IsFalse(map.IsWalkable(new HexCoord(5, 5)));
            Assert.IsTrue(map.BlocksLineOfFire(new HexCoord(1, 0)));
            Assert.IsTrue(map.BlocksLineOfFire(new HexCoord(5, 5)));
            Assert.IsFalse(map.BlocksLineOfFire(HexCoord.Zero));
        }

        [Test]
        public void WallVariants_BlockLikeWalls_AndReportTheirSettings()
        {
            var map = new HexMap();
            map.SetTile(HexTile.Floor(HexCoord.Zero));
            map.SetTile(HexTile.BouncyWall(new HexCoord(1, 0)));
            map.SetTile(HexTile.SpikedWall(new HexCoord(2, 0), 3, SpikeDamageMode.ScaledBySpeed));

            Assert.IsFalse(map.IsWalkable(new HexCoord(1, 0)));
            Assert.IsTrue(map.BlocksLineOfFire(new HexCoord(2, 0)));

            Assert.IsTrue(map.TryGetWall(new HexCoord(1, 0), out var bouncy));
            Assert.AreEqual(WallKind.Bouncy, bouncy.Kind);
            Assert.IsTrue(map.TryGetWall(new HexCoord(2, 0), out var spiked));
            Assert.AreEqual(WallSettings.Spiked(3, SpikeDamageMode.ScaledBySpeed), spiked);

            Assert.IsFalse(map.TryGetWall(HexCoord.Zero, out _));
            Assert.IsFalse(map.TryGetWall(new HexCoord(5, 5), out var offMap));
            Assert.AreEqual(WallKind.Normal, offMap.Kind);
        }

        [Test]
        public void SpikeDamage_FixedOrScaledBySpeed()
        {
            Assert.AreEqual(3, WallSettings.Spiked(3).DamageFor(4));
            Assert.AreEqual(12, WallSettings.Spiked(3, SpikeDamageMode.ScaledBySpeed).DamageFor(4));
            Assert.AreEqual(0, WallSettings.Bouncy.DamageFor(4));
        }

        [Test]
        public void Validate_AcceptsReciprocalPortals()
        {
            var map = new HexMap();
            map.SetTile(HexTile.PortalTile(new HexCoord(0, 0), new HexCoord(3, 0), 1));
            map.SetTile(HexTile.PortalTile(new HexCoord(3, 0), new HexCoord(0, 0), 5));
            Assert.IsEmpty(map.Validate());
        }

        [Test]
        public void Validate_FlagsBrokenPortals()
        {
            var map = new HexMap();
            map.SetTile(HexTile.PortalTile(new HexCoord(0, 0), new HexCoord(9, 9)));           // off map
            map.SetTile(HexTile.PortalTile(new HexCoord(1, 0), new HexCoord(2, 0)));           // target not a portal
            map.SetTile(HexTile.Floor(new HexCoord(2, 0)));
            map.SetTile(HexTile.PortalTile(new HexCoord(3, 0), new HexCoord(3, 0)));           // self
            map.SetTile(HexTile.PortalExit(new HexCoord(6, 0)));                               // exit nobody uses

            var problems = map.Validate();
            Assert.That(problems.Any(p => p.Contains(new HexCoord(0, 0).ToString()) && p.Contains("off the map")));
            Assert.That(problems.Any(p => p.Contains(new HexCoord(1, 0).ToString()) && p.Contains("not a portal")));
            Assert.That(problems.Any(p => p.Contains(new HexCoord(3, 0).ToString()) && p.Contains("itself")));
            Assert.That(problems.Any(p => p.Contains(new HexCoord(6, 0).ToString()) && p.Contains("no entrances")));
            Assert.IsFalse(map.TryGetPortalExit(new HexCoord(0, 0), out _, out _));
        }

        [Test]
        public void Validate_AcceptsOneWayAndManyToOnePortals()
        {
            var map = new HexMap();
            var exit = new HexCoord(5, 0);
            var pairEnd = new HexCoord(0, 3);
            map.SetTile(HexTile.PortalExit(exit));
            map.SetTile(HexTile.PortalTile(new HexCoord(0, 0), exit, 1));
            map.SetTile(HexTile.PortalTile(new HexCoord(1, 0), exit, 2));
            // entrances into one side of a two-way pair
            map.SetTile(HexTile.PortalTile(new HexCoord(0, 2), pairEnd));
            map.SetTile(HexTile.PortalTile(pairEnd, new HexCoord(2, 2)));
            map.SetTile(HexTile.PortalTile(new HexCoord(2, 2), pairEnd));

            Assert.IsEmpty(map.Validate());
            CollectionAssert.AreEquivalent(new[] { new HexCoord(0, 0), new HexCoord(1, 0) }, map.EntrancesTo(exit));
            CollectionAssert.AreEquivalent(new[] { new HexCoord(0, 2), new HexCoord(2, 2) }, map.EntrancesTo(pairEnd));
        }

        [Test]
        public void PortalExit_SendsNothingAnywhere()
        {
            var map = new HexMap();
            var exit = new HexCoord(3, 0);
            map.SetTile(HexTile.PortalExit(exit));
            map.SetTile(HexTile.PortalTile(new HexCoord(0, 0), exit, 2));
            map.SetTile(HexTile.PortalTile(new HexCoord(1, 0), exit, 4));

            Assert.IsFalse(map.TryGetPortalExit(exit, out _, out _));
            Assert.IsTrue(map.TryGetPortalExit(new HexCoord(0, 0), out var a, out int rotA));
            Assert.IsTrue(map.TryGetPortalExit(new HexCoord(1, 0), out var b, out int rotB));
            Assert.AreEqual(exit, a);
            Assert.AreEqual(exit, b);
            Assert.AreEqual(2, rotA);
            Assert.AreEqual(4, rotB);
        }

        static HexMap FloorHexagon(int radius)
        {
            var map = new HexMap();
            foreach (var coord in HexCoord.Range(HexCoord.Zero, radius))
                map.SetTile(HexTile.Floor(coord));
            return map;
        }

        [Test]
        public void RedirectThroughPortals_JumpsAndTurnsTheRemainingSteps()
        {
            var map = FloorHexagon(4);
            var entrance = new HexCoord(1, 0);
            var exit = new HexCoord(-2, 2);
            map.SetTile(HexTile.PortalExit(exit));
            map.SetTile(HexTile.PortalTile(entrance, exit, 2));

            var steps = new List<HexDirection> { HexDirection.D0, HexDirection.D0, HexDirection.D0 };
            var end = map.RedirectThroughPortals(HexCoord.Zero, steps, out int rotation);

            Assert.AreEqual(2, rotation);
            CollectionAssert.AreEqual(new[] { HexDirection.D0, HexDirection.D2, HexDirection.D2 }, steps);
            Assert.AreEqual(exit.Neighbor(HexDirection.D2).Neighbor(HexDirection.D2), end);
        }

        [Test]
        public void RedirectThroughPortals_StopsAtWallsAndIgnoresExits()
        {
            var map = FloorHexagon(4);
            var exit = new HexCoord(-2, 2);
            map.SetTile(HexTile.PortalExit(exit));
            map.SetTile(HexTile.PortalTile(new HexCoord(1, 0), exit, 1));
            map.SetTile(HexTile.Wall(exit.Neighbor(HexDirection.D1)));

            // the turned step after the jump runs into a wall, so the walk ends on the exit
            var steps = new List<HexDirection> { HexDirection.D0, HexDirection.D0 };
            Assert.AreEqual(exit, map.RedirectThroughPortals(HexCoord.Zero, steps, out _));

            // walking over an exit does nothing
            var overExit = new List<HexDirection> { HexDirection.D0 };
            var end = map.RedirectThroughPortals(exit.Neighbor(HexDirection.D3), overExit, out int rotation);
            Assert.AreEqual(exit, end);
            Assert.AreEqual(0, rotation);
            CollectionAssert.AreEqual(new[] { HexDirection.D0 }, overExit);
        }

        static List<HexDirection> Steps(HexDirection direction, int count) =>
            Enumerable.Repeat(direction, count).ToList();

        [Test]
        public void WalkPlannedMove_NormalWall_EndsTheMoveAndZeroesMomentum()
        {
            var map = FloorHexagon(4);
            map.SetTile(HexTile.Wall(new HexCoord(2, 0)));

            var steps = Steps(HexDirection.D0, 3);
            var momentum = HexDirection.D0.ToOffset() * 3;
            var end = map.WalkPlannedMove(HexCoord.Zero, steps, ref momentum, out var wallHit, out int impactSpeed);

            Assert.AreEqual(new HexCoord(1, 0), end);
            CollectionAssert.AreEqual(new[] { HexDirection.D0 }, steps);
            Assert.AreEqual(HexCoord.Zero, momentum);
            Assert.IsNull(wallHit);
            Assert.AreEqual(3, impactSpeed);
        }

        [Test]
        public void WalkPlannedMove_SpikedWall_ReportsTheHitAndSpeed()
        {
            var map = FloorHexagon(4);
            var spikes = new HexCoord(2, 0);
            map.SetTile(HexTile.SpikedWall(spikes, 10));

            var steps = Steps(HexDirection.D0, 2);
            var momentum = HexDirection.D0.ToOffset() * 2;
            map.WalkPlannedMove(HexCoord.Zero, steps, ref momentum, out var wallHit, out int impactSpeed);

            Assert.AreEqual(spikes, wallHit);
            Assert.AreEqual(2, impactSpeed);
            Assert.AreEqual(HexCoord.Zero, momentum);
        }

        [Test]
        public void WalkPlannedMove_BouncyWall_ReversesTheRestOfTheMoveForFree()
        {
            var map = FloorHexagon(4);
            map.SetTile(HexTile.BouncyWall(new HexCoord(2, 0)));

            var steps = Steps(HexDirection.D0, 3);
            var momentum = HexDirection.D0.ToOffset() * 3;
            var end = map.WalkPlannedMove(HexCoord.Zero, steps, ref momentum, out var wallHit, out _);

            // one step to (1,0), bounce without spending a step, then two steps back
            Assert.AreEqual(new HexCoord(-1, 0), end);
            CollectionAssert.AreEqual(new[] { HexDirection.D0, HexDirection.D3, HexDirection.D3 }, steps);
            Assert.AreEqual(HexDirection.D3.ToOffset() * 3, momentum);
            Assert.IsNull(wallHit);
        }

        [Test]
        public void WalkPlannedMove_WedgedBetweenBouncyWalls_Stops()
        {
            var map = FloorHexagon(4);
            map.SetTile(HexTile.BouncyWall(new HexCoord(1, 0)));
            map.SetTile(HexTile.BouncyWall(new HexCoord(-1, 0)));

            var steps = Steps(HexDirection.D0, 2);
            var momentum = HexDirection.D0.ToOffset() * 2;
            var end = map.WalkPlannedMove(HexCoord.Zero, steps, ref momentum, out _, out _);

            Assert.AreEqual(HexCoord.Zero, end);
            Assert.IsEmpty(steps);
            Assert.AreEqual(HexCoord.Zero, momentum);
        }

        [Test]
        public void WalkPlannedMove_BoostAlongMovement_AddsSteps()
        {
            var map = FloorHexagon(4);
            map.SetTile(HexTile.BoostTile(new HexCoord(1, 0), BoostSettings.Along(1)));

            var steps = Steps(HexDirection.D0, 2);
            var momentum = HexDirection.D0.ToOffset() * 2;
            var end = map.WalkPlannedMove(HexCoord.Zero, steps, ref momentum, out _, out _);

            Assert.AreEqual(new HexCoord(3, 0), end);
            Assert.AreEqual(3, steps.Count);
            Assert.AreEqual(HexDirection.D0.ToOffset() * 3, momentum);
        }

        [Test]
        public void WalkPlannedMove_Friction_StopsOnTheTile()
        {
            var map = FloorHexagon(4);
            map.SetTile(HexTile.BoostTile(new HexCoord(1, 0), BoostSettings.Along(-2)));

            var steps = Steps(HexDirection.D0, 2);
            var momentum = HexDirection.D0.ToOffset() * 2;
            var end = map.WalkPlannedMove(HexCoord.Zero, steps, ref momentum, out _, out _);

            Assert.AreEqual(new HexCoord(1, 0), end);
            Assert.AreEqual(1, steps.Count);
            Assert.AreEqual(HexCoord.Zero, momentum);
        }

        [Test]
        public void WalkPlannedMove_FixedBoost_TurnsTheRestOfTheMove()
        {
            var map = FloorHexagon(4);
            var boost = new HexCoord(1, 0);
            map.SetTile(HexTile.BoostTile(boost, BoostSettings.Fixed(0, HexDirection.D1)));

            var steps = Steps(HexDirection.D0, 3);
            var momentum = HexDirection.D0.ToOffset() * 3;
            var end = map.WalkPlannedMove(HexCoord.Zero, steps, ref momentum, out _, out _);

            CollectionAssert.AreEqual(new[] { HexDirection.D0, HexDirection.D1, HexDirection.D1 }, steps);
            Assert.AreEqual(boost.Neighbor(HexDirection.D1).Neighbor(HexDirection.D1), end);
            Assert.AreEqual(HexDirection.D1.ToOffset() * 3, momentum);
        }

        [Test]
        public void WalkPlannedMove_Portal_MatchesRedirectThroughPortals()
        {
            var map = FloorHexagon(4);
            var exit = new HexCoord(-2, 2);
            map.SetTile(HexTile.PortalExit(exit));
            map.SetTile(HexTile.PortalTile(new HexCoord(1, 0), exit, 2));

            var redirected = Steps(HexDirection.D0, 3);
            var expectedEnd = map.RedirectThroughPortals(HexCoord.Zero, redirected, out int rotation);

            var walked = Steps(HexDirection.D0, 3);
            var momentum = HexDirection.D0.ToOffset() * 3;
            var end = map.WalkPlannedMove(HexCoord.Zero, walked, ref momentum, out _, out _);

            Assert.AreEqual(expectedEnd, end);
            CollectionAssert.AreEqual(redirected, walked);
            Assert.AreEqual((HexDirection.D0.ToOffset() * 3).RotateAround(HexCoord.Zero, rotation), momentum);
        }

        [Test]
        public void Definition_RoundTripsThroughHexMap()
        {
            var definition = ScriptableObject.CreateInstance<HexMapDefinition>();
            var heal = ScriptableObject.CreateInstance<HealPickup>();
            try
            {
                var map = new HexMap();
                map.SetTile(HexTile.Floor(new HexCoord(0, 0)));
                map.SetTile(HexTile.Wall(new HexCoord(1, 0)));
                map.SetTile(HexTile.PickupPoint(new HexCoord(2, 0), heal));
                map.SetTile(HexTile.BouncyWall(new HexCoord(3, 0)));
                map.SetTile(HexTile.SpikedWall(new HexCoord(4, 0), 2, SpikeDamageMode.ScaledBySpeed));
                map.SetTile(HexTile.BoostTile(new HexCoord(0, 1), BoostSettings.Fixed(-2, HexDirection.D4)));
                map.SetTile(HexTile.PortalTile(new HexCoord(1, 1), new HexCoord(2, 1), 2));
                map.SetTile(HexTile.PortalTile(new HexCoord(2, 1), new HexCoord(1, 1), 4));
                map.SetTile(HexTile.HealTile(new HexCoord(3, 1), 2));
                map.SetTile(HexTile.HarmTile(new HexCoord(4, 1), 3, HealthTrigger.OnStop));
                map.SetTile(HexTile.KillTile(new HexCoord(0, 2)));
                map.SetTile(HexTile.PortalExit(new HexCoord(1, 2)));
                map.SetTile(HexTile.PortalTile(new HexCoord(2, 2), new HexCoord(1, 2), 3));

                definition.Write(map);
                var rebuilt = definition.Build();

                Assert.AreEqual(map.Count, rebuilt.Count);
                foreach (var tile in map.Tiles)
                {
                    Assert.IsTrue(rebuilt.TryGetTile(tile.Coord, out var other));
                    Assert.AreEqual(tile.Type, other.Type);
                    Assert.AreEqual(tile.Boost, other.Boost);
                    Assert.AreEqual(tile.Portal, other.Portal);
                    Assert.AreEqual(tile.Pickup, other.Pickup);
                    Assert.AreEqual(tile.WallSettings, other.WallSettings);
                    Assert.AreEqual(tile.Health, other.Health);
                }
                Assert.IsEmpty(definition.Validate());
            }
            finally
            {
                Object.DestroyImmediate(definition);
                Object.DestroyImmediate(heal);
            }
        }
    }
}
