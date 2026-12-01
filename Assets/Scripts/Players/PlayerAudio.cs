using FMOD.Studio;
using UnholyTrinity.Audio;

namespace UnholyTrinity.Players
{
public partial class Player
{
    private void PlayPickupAudio(PickupArgs type)
    {
        EventInstance pickupAudio = AudioManager.Instance.CreateInstance(FmodEvents.Instance.Pickup);
        pickupAudio.setParameterByNameWithLabel("Pickup", type.ToString());
        AudioManager.Instance.PlayOneShot(pickupAudio, gameObject);
    }
}
}