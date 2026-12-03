using FMODUnity;
using NaughtyAttributes;
using UnityEngine;

namespace UnholyTrinity.Audio
{
    [CreateAssetMenu(fileName = "AnnouncerPack",
        menuName = "Unholy Trinity/Audio/AnnouncerPack")]
    public class AnnouncerPack : ScriptableObject
    {
        [field: BoxGroup("Announcer")]
        [field: SerializeField]
        public EventReference LevelStart { get; private set; }

        [field: BoxGroup("Announcer")]
        [field: SerializeField]
        public EventReference Achievement { get; private set; }

        [field: BoxGroup("Announcer")]
        [field: SerializeField]
        public EventReference FragRemaining { get; private set; }
    }
}
