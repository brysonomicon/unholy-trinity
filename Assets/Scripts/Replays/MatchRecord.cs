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
