using FMODUnity;
using UnholyTrinity.Audio;
using UnholyTrinity.Weapons;
using UnityEngine;

namespace UnholyTrinity.Players
{
public partial class Player
{
    [Header("Audio")]
    [SerializeField] private StudioEventEmitter footstepEmitter;
    [SerializeField] private StudioEventEmitter weaponEmitter;
    private void PlayPickupAudio(PickupArgs type) =>
        AudioManager.PlayOneShot(
            FmodEvents.Instance.Pickup,
            gameObject,
            FmodEventParameterNames.k_PickupArgName,
            type.ToString()
        );

    private void PlayHurtAudio()
    {
        //No need to play hurt audio if you get turned into chunky salsa
        if (CurrentHealth < gibLimit)
        {
            AudioManager.PlayOneShot(FmodEvents.Instance.Gib, transform.position);
            return;
        }

        PlayerHurtArgs hurtState = PlayerHurtArgs.HealthHigh;

        if (IsDead)
        {
            hurtState = PlayerHurtArgs.Death;
        }
        else if (CurrentHealth < hurtBoundary)
        {
            hurtState = PlayerHurtArgs.HealthLow;
        }

        AudioManager.PlayOneShot(
            FmodEvents.Instance.PlayerHurt,
            gameObject,
            FmodEventParameterNames.k_PlayerHurtName,
            hurtState.ToString()
        );
    }

    private void PlayWeaponAudio(WeaponData weapon, WeaponArgs audioType)
    {
        if (weaponEmitter.IsPlaying())
        {
            weaponEmitter.Stop();
        }
        var weaponAudio = weapon.WeaponAudioEvent;
        weaponEmitter.EventReference = weaponAudio;
        weaponEmitter.EventInstance.setParameterByNameWithLabel(FmodEventParameterNames.k_WeaponArgName,  audioType.ToString());
        weaponEmitter.Play();
    }

    public void StopWeaponAudio()
    {
        weaponEmitter.Stop();
    }
}
}