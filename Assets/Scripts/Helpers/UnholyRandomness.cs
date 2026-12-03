using System;

namespace UnholyTrinity.Helpers
{
    public static class UnholyRandomness
    {
        public static int Seed { get; private set; }

        private static Random _rng = new();

        public static void Init()
        {
            Init(Environment.TickCount);
        }

        public static void Init(int seed)
        {
            Seed = seed;
            _rng = new Random(seed);
        }

        public static float Value => (float)_rng.NextDouble();

        public static int Range(int minInclusive, int maxExclusive)
        {
            return _rng.Next(minInclusive, maxExclusive);
        }
    }
}
