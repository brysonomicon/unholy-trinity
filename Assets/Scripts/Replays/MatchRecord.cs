using System;
using System.Collections.Generic;
using UnholyTrinity.Hex;
using UnholyTrinity.Weapons;

namespace UnholyTrinity.Replays
{
    // everything needed to rebuild a match: the map, the rng seed and every
    // players plan for every turn. plain fields only so JsonUtility can write it
    [Serializable]
    public class MatchRecord
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public string MapId;
        public int Seed;

        // false until the match has a real ending, a partial record can be resumed
        public bool Complete;

        public List<TurnRecord> Turns = new();
    }

    [Serializable]
    public class TurnRecord
    {
        // same order as GameManager.Players, index 0 is player 1
        public List<PlayerPlanRecord> Players = new();

        // checksum of the game state once this turn resolved, used to catch replay desyncs
        public int StateHash;
    }

    [Serializable]
    public class PlayerPlanRecord
    {
        // one per planned tick, can be fewer than TicksPerTurn
        public List<TickRecord> Ticks = new();
    }

    // the choices a player made for one tick. derived values like the move path
    // and momentum are rebuilt by the planning code when the record is applied
    [Serializable]
    public class TickRecord
    {
        // index into Player.Weapons, -1 holds fire
        public int WeaponIndex = -1;

        public bool HasTarget;
        public int TargetQ;
        public int TargetR;

        public AimDirection Aim;

        // false is a brake/hold
        public bool HasDirection;
        public HexDirection Direction;

        public HexCoord? Target => HasTarget
            ? new HexCoord(TargetQ, TargetR)
            : null;

        public HexDirection? MoveDirection => HasDirection
            ? Direction
            : null;
    }
}
