using UnholyTrinity.Audio;

namespace UnholyTrinity.Players
{
public partial class Player
{
    private void PlayPickupAudio(PickupArgs type) =>
        AudioManager.Instance.PlayOneShot(
            FmodEvents.Instance.Pickup,
            gameObject,
            FmodEventParameterNames.k_PickupArgName,
            type.ToString()
        );

    private void PlayHurtAudio()
    {
        PlayerHurtArgs hurtState = PlayerHurtArgs.HealthHigh;

        if (IsDead)
        {
            hurtState = PlayerHurtArgs.Death;
        }
        else if (CurrentHealth < hurtBoundary)
        {
            hurtState = PlayerHurtArgs.HealthLow;
        }
        AudioManager.Instance.PlayOneShot(
            FmodEvents.Instance.PlayerHurt,
            gameObject,
            FmodEventParameterNames.k_PlayerHurtName,
            hurtState.ToString()
        );
    }
}
}