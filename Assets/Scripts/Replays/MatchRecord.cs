using System;
using System.Collections.Generic;
using UnholyTrinity.Hex;
using UnholyTrinity.Weapons;

namespace UnholyTrinity.Replays
{
    [Serializable]
    public class MatchRecord
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public string MapId;
        public int Seed;

        public bool Complete;

        public List<TurnRecord> Turns = new();
    }

    // constants for the desync check hashes.
    // changes will cause desyncs in old replays.
    // bump MatchRecord.CurrentVersion if you change them
    public static class StateHash
    {
        // non-zero start so leading zero fields still affect the hash
        public const int Seed = 17;

        // odd prime: keeps field order significant and mixes bits as the int overflows
        public const int Multiplier = 31;

        // start for StableHash. string.GetHashCode isn't stable across runs or runtimes,
        public const int StringSeed = 23;
    }

    [Serializable]
    public class TurnRecord
    {
        public List<PlayerPlanRecord> Players = new();

        public bool Resolved;

        public int StateHash;
    }

    [Serializable]
    public class PlayerPlanRecord
    {
        public List<TickRecord> Ticks = new();
    }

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
