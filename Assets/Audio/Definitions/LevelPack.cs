using FMODUnity;
using NaughtyAttributes;
using UnityEngine;

namespace Pulsar.Audio
{
[CreateAssetMenu(fileName = "NewLevelPack", menuName = "Unholy Trinity/Audio/LevelPack")]
public class LevelPack : ScriptableObject
{
    [field: BoxGroup("Level")]
    [field: SerializeField]
    public EventReference BGM { get; private set; }

    [field: BoxGroup("Level")]
    [field: SerializeField]
    public EventReference NewPhase { get; private set; }

    [field: BoxGroup("Level")]
    [field: SerializeField]
    public EventReference NewTurn { get; private set; }
}
}