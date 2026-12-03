using UnholyTrinity.Hex;
using UnholyTrinity.Replays;
using UnholyTrinity.Weapons;
using UnityEngine;

namespace UnholyTrinity.Players
{
    public partial class Player
    {
        public PlayerPlanRecord ToPlanRecord()
        {
            PlayerPlanRecord record = new();

            foreach (UnholyAction action in _plannedActions)
            {
                TickRecord tick = new()
                {
                    WeaponIndex = action.PlannedShot != null
                        ? weapons.IndexOf(action.PlannedShot)
                        : -1,
                    HasTarget = action.PlannedTarget.HasValue,
                    Aim = action.PlannedAim,
                    HasDirection = action.PlannedDirection.HasValue,
                };

                if (action.PlannedTarget.HasValue)
                {
                    tick.TargetQ = action.PlannedTarget.Value.Q;
                    tick.TargetR = action.PlannedTarget.Value.R;
                }

                if (action.PlannedDirection.HasValue)
                {
                    tick.Direction = action.PlannedDirection.Value;
                }

                record.Ticks.Add(tick);
            }

            return record;
        }

        public bool ApplyPlanRecord(PlayerPlanRecord record)
        {
            bool matches = true;

            for (int i = 0; i < record.Ticks.Count; i++)
            {
                TickRecord tick = record.Ticks[i];

                ApplyRecordedShot(tick);
                AdvancePlanningStep();

                ApplyRecordedAim(tick.Aim);
                AdvancePlanningStep();

                PlanMove(tick.MoveDirection);

                matches &= PlanMatches(tick, i);

                bool isLastTick = i == record.Ticks.Count - 1;

                if (isLastTick)
                {
                    continue;
                }

                if (!CanAdvancePlanningStep)
                {
                    Debug.LogWarning($"{name} can't advance planning step after tick {i} when applying plan record");
                    return false;
                }

                AdvancePlanningStep();
            }

            return matches;
        }

        private void ApplyRecordedShot(TickRecord tick)
        {
            if (tick.WeaponIndex < 0 || tick.WeaponIndex >= weapons.Count)
            {
                PlanHoldFire();
                return;
            }

            Weapon weapon = weapons[tick.WeaponIndex];
            SelectWeapon(weapon);

            if (tick.Target.HasValue)
            {
                SelectTile(tick.Target.Value);
            }

            PlanShot(weapon);
        }

        private void ApplyRecordedAim(AimDirection target)
        {
            for (int i = 0; i < AimDirectionCount; i++)
            {
                int stepsCcw = ((int)target - (int)PlanningAction.PlannedAim + AimDirectionCount) %
                               AimDirectionCount;

                if (stepsCcw == 0)
                {
                    return;
                }

                bool clockwise = stepsCcw > AimDirectionCount / 2;

                if (!CanPlanRotation(clockwise))
                {
                    return;
                }

                PlanRotation(clockwise);
            }
        }

        private bool PlanMatches(TickRecord tick, int tickIndex)
        {
            UnholyAction action = _plannedActions[tickIndex];
            int weaponIndex = action.PlannedShot != null
                ? weapons.IndexOf(action.PlannedShot)
                : -1;

            bool matches = weaponIndex == tick.WeaponIndex &&
                           action.PlannedTarget == tick.Target &&
                           action.PlannedAim == tick.Aim &&
                           action.PlannedDirection == tick.MoveDirection;

            if (!matches)
            {
                Debug.LogWarning($"{name} replay tick {tickIndex} didn't apply as recorded. " +
                                 $"weapon {weaponIndex}/{tick.WeaponIndex}, " +
                                 $"target {action.PlannedTarget}/{tick.Target}, " +
                                 $"aim {action.PlannedAim}/{tick.Aim}, " +
                                 $"move {action.PlannedDirection}/{tick.MoveDirection}");
            }

            return matches;
        }

        public int GetStateHash()
        {
            unchecked
            {
                int hash = StateHash.Seed;
                hash = hash * StateHash.Multiplier + Coord.Q;
                hash = hash * StateHash.Multiplier + Coord.R;
                hash = hash * StateHash.Multiplier + Momentum.Q;
                hash = hash * StateHash.Multiplier + Momentum.R;
                hash = hash * StateHash.Multiplier + (int)CurrentAimDirection;
                hash = hash * StateHash.Multiplier + CurrentHealth;
                hash = hash * StateHash.Multiplier + CurrentArmour;
                hash = hash * StateHash.Multiplier + Score;
                hash = hash * StateHash.Multiplier + _nextFireTick;

                foreach (Weapon weapon in weapons)
                {
                    hash = hash * StateHash.Multiplier + StableHash(weapon.Data.name);
                    hash = hash * StateHash.Multiplier + weapon.Ammo;
                }

                return hash;
            }
        }

        private static int StableHash(string text)
        {
            unchecked
            {
                int hash = StateHash.StringSeed;

                foreach (char c in text)
                {
                    hash = hash * StateHash.Multiplier + c;
                }

                return hash;
            }
        }
    }
}
