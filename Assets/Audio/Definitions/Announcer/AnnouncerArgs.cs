namespace UnholyTrinity.Audio
{
public enum FragRemaining
{
    One = 1,
    Two = 2,
    Three = 3,
}

public enum AchievementType
{
    DoubleRail,
    FirstFrag,
    DoubleKill,
    TripleKill,
    QuadKill,
    Perfect
}
public static class AnnouncerParameterNames
{
    public const string k_FragRemaining = "FragRemaining";
    public const string k_Achievement = "Achievement";
}
}