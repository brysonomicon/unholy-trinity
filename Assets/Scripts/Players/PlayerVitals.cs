using JetBrains.Annotations;
using UnholyTrinity.Audio;
using UnityEngine;

namespace UnholyTrinity.Players
{
public partial class Player
{
    #region Health

    // armour absorbs its share of the hit first, then the rest comes off health. every damage
    // source (weapons, beams, harm tiles) comes through here, so they all go through armour
    public void TakeDamage(int damageAmount, [CanBeNull] Player attacker)
    {
        if (IsDead || damageAmount <= 0)
        {
            return;
        }

        int absorbed = GetArmourAbsorbed(damageAmount, CurrentArmour, armourAbsorbPercent, roundAbsorbUp);
        CurrentArmour -= absorbed;
        damageAmount -= absorbed;

        CurrentHealth = Mathf.Max(CurrentHealth - damageAmount, 0);
        Debug.Log(
            $"{name} took {damageAmount} damage (ouch), {absorbed} absorbed by armour, " +
            $"{CurrentHealth} health and {CurrentArmour} armour remaining");

        HealthChangedEvent?.Invoke(this);

        if (IsDead)
        {
            HandleDeath(attacker);
        }
        PlayHurtAudio();
    }

    public bool TryHeal(int amount)
    {
        if (IsDead || amount <= 0 || CurrentHealth >= maxHealth)
        {
            Debug.Log(
                $"{name} cannot be healed (dead: {IsDead}, amount: {amount}, current: {CurrentHealth}/{maxHealth})");
            return false;
        }

        CurrentHealth = Mathf.Min(CurrentHealth + amount, maxHealth);
        Debug.Log($"{name} healed {amount} health, now at {CurrentHealth}/{maxHealth}");
        HealthChangedEvent?.Invoke(this);
        PlayPickupAudio(PickupArgs.Health);
        return true;
    }

    public bool TryAddArmour(int amount)
    {
        if (IsDead || amount <= 0 || CurrentArmour >= maxArmour)
        {
            Debug.Log(
                $"{name} cannot gain armour (dead: {IsDead}, amount: {amount}, current: {CurrentArmour}/{maxArmour})");
            return false;
        }

        CurrentArmour = Mathf.Min(CurrentArmour + amount, maxArmour);
        Debug.Log($"{name} gained {amount} armour, now at {CurrentArmour}/{maxArmour}");
        HealthChangedEvent?.Invoke(this);
        PlayPickupAudio(PickupArgs.Armor);
        return true;
    }

    // whole-number math so results don't drift. never absorbs more armour than there is.
    // static so the plan forecast absorbs damage exactly the same way
    private static int GetArmourAbsorbed(int damageAmount, int armour, int absorbPercent, bool roundUp)
    {
        if (armour <= 0)
        {
            return 0;
        }

        int rounding = roundUp ? 99 : 0;
        int share = (damageAmount * absorbPercent + rounding) / 100;
        return Mathf.Min(share, armour);
    }

    // kills outright, e.g. lava or a fall into the void
    public void Kill()
    {
        if (IsDead)
        {
            return;
        }

        CurrentHealth = 0;
        Debug.Log($"{name} died. RIP");
        HealthChangedEvent?.Invoke(this);
        HandleDeath(null);
    }

    private void HandleDeath([CanBeNull] Player killer)
    {
        Debug.Log($"{name} died. RIP");
        characterModel.SetActive(false);
        StopProjecting();
        DiedEvent?.Invoke(this, killer);
        //TODO: Play death audio
    }

    #endregion
}
}