namespace UnholyTrinity.Audio
{
public enum MusicIntensityArgs
{
    Low,
    Medium,
    High
}
//As a note to anyone looking in here; the NewPhase args are the same as the SAMType
//and the NewTurn args are the same as the TurnPhase
public enum PlayerHurtArgs
{
    HealthHigh,
    HealthLow,
    Death
}

public enum PlayerStepArgs
{
    Dry,
    Lava,
    Gore
}
public enum PickupArgs
{
    Armor,
    Health,
    Weapon
}

public enum RocketSfxArgs
{
    Move,
    Explode
}

public enum ButtonArgs
{
    Hover,
    Click
}

public enum GhostArgs
{
    Collect,
    Project,
    Recall
}

public enum WeaponArgs
{
    Fire,
    Reload
}

public static class FmodEventParameterNames
{
    public static readonly string RocketSfxArgName = "Rocket";
    public static readonly string WeaponArgName = "WeaponState";
    public static readonly string PickupArgName = "Pickup";
    public static readonly string PlayerHurtName = "PlayerHit";
}
}