namespace UnholyTrinity.Replays
{
    public static class ReplaySession
    {
        public static MatchRecord Pending { get; private set; }
        public static string FilePath { get; private set; }

        public static bool IsActive => Pending != null;

        public static void Set(MatchRecord record, string filePath)
        {
            Pending = record;
            FilePath = filePath;
        }

        public static void Clear()
        {
            Pending = null;
            FilePath = null;
        }
    }
}
