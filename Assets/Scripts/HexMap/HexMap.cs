using System.Collections.Generic;
using System.Linq;

namespace UnholyTrinity.Hex
{
    /// <summary>
    /// The logical map: a sparse set of tiles, so any shape is allowed. Hexes with no tile are off-map
    /// and behave like walls. Pure data with no Unity dependencies, so it is safe for simulation and tests.
    /// </summary>
    public class HexMap
    {
        readonly Dictionary<HexCoord, HexTile> tiles = new Dictionary<HexCoord, HexTile>();

        public IReadOnlyCollection<HexTile> Tiles => tiles.Values;
        public int Count => tiles.Count;

        public HexTile this[HexCoord coord] => tiles[coord];

        public bool Contains(HexCoord coord) => tiles.ContainsKey(coord);

        public bool TryGetTile(HexCoord coord, out HexTile tile) => tiles.TryGetValue(coord, out tile);

        public bool IsWalkable(HexCoord coord) => tiles.TryGetValue(coord, out var tile) && tile.IsWalkable;

        public bool BlocksLineOfFire(HexCoord coord) => !tiles.TryGetValue(coord, out var tile) || tile.BlocksLineOfFire;

        /// <summary>
        /// The wall variant at <paramref name="coord"/>. False for non-wall tiles and for off-map hexes,
        /// which callers should treat as normal walls.
        /// </summary>
        public bool TryGetWall(HexCoord coord, out WallSettings wall)
        {
            if (tiles.TryGetValue(coord, out var tile) && tile.Type == TileType.Wall)
            {
                wall = tile.WallSettings;
                return true;
            }
            wall = default;
            return false;
        }

        public void SetTile(HexTile tile) => tiles[tile.Coord] = tile;

        public bool RemoveTile(HexCoord coord) => tiles.Remove(coord);

        public void Clear() => tiles.Clear();

        public IEnumerable<HexCoord> Neighbors(HexCoord coord, bool walkableOnly = false)
        {
            for (int i = 0; i < HexDirectionExtensions.Count; i++)
            {
                var n = coord.Neighbor((HexDirection)i);
                if (walkableOnly ? IsWalkable(n) : Contains(n))
                    yield return n;
            }
        }

        public bool TryGetPortalExit(HexCoord coord, out HexCoord exit, out int rotationSteps)
        {
            if (tiles.TryGetValue(coord, out var tile) && tile.Type == TileType.Portal && tile.Portal.IsEntrance
                && tile.Portal.Target != coord && tiles.TryGetValue(tile.Portal.Target, out var target) 
                && target.Type == TileType.Portal)
            {
                exit = tile.Portal.Target;
                rotationSteps = tile.Portal.RotationSteps;
                return true;
            }

            exit = coord;
            rotationSteps = 0;
            return false;
        }

        /// <summary>
        /// Where a unit standing on <paramref name="coord"/> ends up: the portal's target on an entrance,
        /// otherwise <paramref name="coord"/>.
        /// </summary>
        public HexCoord ThroughPortal(HexCoord coord)
        {
            TryGetPortalExit(coord, out var exit, out _);
            return exit;
        }

        /// <summary>
        /// Walks <paramref name="steps"/> from <paramref name="start"/> the way a mover does: stops at the first
        /// unwalkable hex, and on stepping onto a portal entrance jumps to its target and rotates every remaining
        /// step by the portal's rotation, in place. Returns where the walk ends.
        /// </summary>
        /// <param name="totalRotation">Sum of the rotations of every portal crossed, for turning momentum to match.</param>
        public HexCoord RedirectThroughPortals(HexCoord start, IList<HexDirection> steps, out int totalRotation)
        {
            totalRotation = 0;
            var current = start;
            for (int i = 0; i < steps.Count; i++)
            {
                var next = current.Neighbor(steps[i]);
                if (!IsWalkable(next))
                    break;
                current = next;

                if (TryGetPortalExit(current, out var exit, out int rotation))
                {
                    current = exit;
                    totalRotation += rotation;
                    for (int j = i + 1; j < steps.Count; j++)
                        steps[j] = steps[j].Rotate(rotation);
                }
            }
            return current;
        }

        /// <summary>
        /// Walks <paramref name="steps"/> from <paramref name="start"/> and bakes every tile a mover passes into
        /// the plan, rewriting <paramref name="steps"/> and <paramref name="momentum"/> in place:
        /// portals jump and turn the rest of the move, boost tiles add or remove remaining steps (and fixed ones
        /// turn them), bouncy walls reverse the rest of the move at no step cost, and any other wall ends the move
        /// and zeroes momentum. Returns where the walk ends.
        /// </summary>
        /// <param name="wallHit">The spiked wall the move ran into, if any.</param>
        /// <param name="impactSpeed">Speed when the move ran into a wall, 0 if it didn't.</param>
        public HexCoord WalkPlannedMove(HexCoord start, List<HexDirection> steps, ref HexCoord momentum,
            out HexCoord? wallHit, out int impactSpeed)
        {
            wallHit = null;
            impactSpeed = 0;
            var current = start;
            bool bouncedSinceLastMove = false;
            // prevents infinite boosting if a boost tile causes a loop (portals, bouncy walls)
            var boostsUsed = new HashSet<HexCoord>();

            for (int i = 0; i < steps.Count; i++)
            {
                var next = current.Neighbor(steps[i]);

                if (!IsWalkable(next))
                {
                    bool bouncy = TryGetWall(next, out var wall) && wall.Kind == WallKind.Bouncy;

                    // a second bounce without moving means the mover is wedged between bouncy walls
                    if (bouncy && !bouncedSinceLastMove)
                    {
                        for (int j = i; j < steps.Count; j++)
                        {
                            steps[j] = steps[j].Opposite();
                        }
                        momentum *= -1;
                        bouncedSinceLastMove = true;
                        i--;
                        continue;
                    }

                    impactSpeed = HexCoord.Distance(HexCoord.Zero, momentum);
                    if (wall.Kind == WallKind.Spiked)
                    {
                        wallHit = next;
                    }
                    momentum = HexCoord.Zero;
                    steps.RemoveRange(i, steps.Count - i);
                    break;
                }

                bouncedSinceLastMove = false;
                current = next;

                if (TryGetPortalExit(current, out var exit, out int rotation))
                {
                    current = exit;
                    momentum = momentum.RotateAround(HexCoord.Zero, rotation);
                    for (int j = i + 1; j < steps.Count; j++)
                    {
                        steps[j] = steps[j].Rotate(rotation);
                    }
                }
                else if (tiles.TryGetValue(current, out var tile) && tile.Type == TileType.Boost
                    && boostsUsed.Add(current))
                {
                    ApplyBoost(tile.Boost, steps, i, ref momentum);
                }
            }

            return current;
        }

        // changes speed by the boost's strength and replaces the steps after index with that many steps
        // along the new direction. moves are always along one axis, so momentum is direction * speed
        static void ApplyBoost(BoostSettings boost, List<HexDirection> steps, int index, ref HexCoord momentum)
        {
            int speed = HexCoord.Distance(HexCoord.Zero, momentum);

            if (speed == 0 && boost.Mode == BoostMode.AlongMovement)
            {
                return;
            }

            var direction = boost.Mode == BoostMode.Fixed
                ? boost.Direction
                : momentum.ToDirection();
            int newSpeed = System.Math.Max(0, speed + boost.Strength);
            int remaining = System.Math.Max(0, steps.Count - index - 1 + boost.Strength);

            steps.RemoveRange(index + 1, steps.Count - index - 1);
            for (int i = 0; i < remaining; i++)
            {
                steps.Add(direction);
            }

            momentum = direction.ToOffset() * newSpeed;
        }

        /// <summary>Every portal entrance that sends units to <paramref name="target"/>.</summary>
        public IEnumerable<HexCoord> EntrancesTo(HexCoord target)
        {
            foreach (var tile in tiles.Values)
            {
                if (tile.Type == TileType.Portal && tile.Portal.IsEntrance && tile.Portal.Target == target
                    && tile.Coord != target)
                {
                    yield return tile.Coord;
                }
            }
        }

        public IEnumerable<HexTile> TilesOfType(TileType type)
        {
            foreach (var tile in tiles.Values)
            {
                if (tile.Type == type)
                    yield return tile;
            }
        }

        public IEnumerable<HexTile> PickupPoints => TilesOfType(TileType.PickupPoint);

        /// <summary>Returns human-readable problems with the map; empty when valid.</summary>
        public List<string> Validate()
        {
            var problems = new List<string>();
            foreach (var tile in tiles.Values)
            {
                if (tile.Type == TileType.Portal)
                    ValidatePortal(tile, problems);
                else if (tile.Type == TileType.PickupPoint)
                    ValidatePickupPoint(tile, problems);
            }
            return problems;
        }

        void ValidatePortal(HexTile tile, List<string> problems)
        {
            if (tile.Portal.ExitOnly)
            {
                if (!EntrancesTo(tile.Coord).Any())
                    problems.Add($"Portal exit {tile.Coord} has no entrances.");
                return;
            }

            var target = tile.Portal.Target;
            if (target == tile.Coord)
                problems.Add($"Portal {tile.Coord} links to itself.");
            else if (!tiles.TryGetValue(target, out var other))
                problems.Add($"Portal {tile.Coord} links to {target}, which is off the map.");
            else if (other.Type != TileType.Portal)
                problems.Add($"Portal {tile.Coord} links to {target}, which is a {other.Type}, not a portal.");
        }

        static void ValidatePickupPoint(HexTile tile, List<string> problems)
        {
            if (!tile.Pickup.HasPickup)
                problems.Add($"Pickup point {tile.Coord} has no pickup assigned.");
        }
    }
}
