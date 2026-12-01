using FMODUnity;
using NaughtyAttributes;
using UnityEngine;

namespace UnholyTrinity.Audio
{
[CreateAssetMenu(fileName = "NewLevelPack", menuName = "Unholy Trinity/Audio/LevelPack")]
public class LevelPack : ScriptableObject
{
    [field: BoxGroup("Level")]
    [field: SerializeField]
    public EventReference BGM { get; private set; }
}
}