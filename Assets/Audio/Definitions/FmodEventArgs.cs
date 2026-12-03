namespace UnholyTrinity.Audio
{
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

public enum WeaponType
{
    Rail,
    RocketLauncher,
    Lightning
}

public enum BGMIntensity
{
    Low,
    Medium,
    High
}

public enum VolumeChannel{
    Master,
    Music,
    SFX,
    Announcer
}

public static class FmodEventParameterNames
{
    public const string k_MasterVolumeName = "GlobalVolume";
    public const string k_MusicVolumeName = "MusicVolume";
    public const string k_SfxVolumeName = "SFXVolume";
    public const string k_AnnouncerVolumeName = "AnnouncerVolume";
    public const string k_MusicIntensityName = "Intensity";
    public const string k_RocketSfxName = "Rocket";
    public const string k_WeaponArgName = "WeaponState";
    public const string k_PickupArgName = "Pickup";
    public const string k_PlayerHurtName = "PlayerHit";
    public const string k_TurnChangedName = "Turn";
    public const string k_GhostArgName = "Ghost";
}
}