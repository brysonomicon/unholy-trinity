using System;

namespace UnholyTrinity.Helpers
{
    // seeded rng for anything that changes gameplay outcomes, so a match can be
    // replayed from its seed. cosmetic scripts should keep using UnityEngine.Random
    // so they can never shift the gameplay sequence
    public static class UnholyRandomness
    {
        public static int Seed { get; private set; }

        private static Random _rng = new();

        // fresh seed for a new match
        public static void Init()
        {
            Init(Environment.TickCount);
        }

        // fixed seed, for replays
        public static void Init(int seed)
        {
            Seed = seed;
            _rng = new Random(seed);
        }

        // 0 inclusive to 1 exclusive
        public static float Value => (float)_rng.NextDouble();

        // max exclusive, same as UnityEngine.Random.Range(int, int)
        public static int Range(int minInclusive, int maxExclusive)
        {
            return _rng.Next(minInclusive, maxExclusive);
        }
    }
}
