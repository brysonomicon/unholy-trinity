using FMODUnity;
using NaughtyAttributes;
using UnityEngine;

namespace UnholyTrinity.Audio
{
[CreateAssetMenu(fileName = "FmodEvents",
    menuName = "Unholy Trinity/Audio/FmodEvents")]
public class FmodEvents : SoSingleton<FmodEvents>
{
    [field: SerializeField] public AnnouncerPack Announcer { get; set; }

    [field: SerializeField] public LevelPack LevelPack { get; set; }

    [field: BoxGroup("Player")]
    [field: SerializeField]
    public EventReference PlayerHurt { get; private set; }

    [field: BoxGroup("Player")]
    [field: SerializeField]
    public EventReference Step { get; private set; }

    [field: BoxGroup("Level")]
    [field:SerializeField]
    public EventReference Resolution { get; private set; }
    
    [field: BoxGroup("Level")]
    [field:SerializeField]
    public EventReference NewTurn { get; private set; }

    [field: BoxGroup("SFX")]
    [field: SerializeField]
    public EventReference Pickup { get; private set; }

    [field: BoxGroup("SFX")]
    [field: SerializeField]
    public EventReference Gib { get; private set; }

    [field: BoxGroup("SFX")]
    [field: SerializeField]
    public EventReference RocketSfx { get; private set; }

    [field: BoxGroup("UI")]
    [field: SerializeField]
    public EventReference Button { get; private set; }

    [field: BoxGroup("UI")]
    [field: SerializeField]
    public EventReference Ghost { get; private set; }

    [field: BoxGroup("Weapons")]
    [field: SerializeField]
    public EventReference Gauntlet { get; private set; }

    [field: BoxGroup("Weapons")]
    [field: SerializeField]
    public EventReference Lightning { get; private set; }

    [field: BoxGroup("Weapons")]
    [field: SerializeField]
    public EventReference Rail { get; private set; }

    [field: BoxGroup("Weapons")]
    [field: SerializeField]
    public EventReference RocketLauncher { get; private set; }

    [field: BoxGroup("Weapons")]
    [field: SerializeField]
    public EventReference WeaponSwitch { get; private set; }
}
}