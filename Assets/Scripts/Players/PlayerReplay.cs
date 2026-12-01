using UnholyTrinity.Hex;
using UnholyTrinity.Replays;
using UnholyTrinity.Weapons;
using UnityEngine;

namespace UnholyTrinity.Players
{
    // converts this turns plan to and from a replay record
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

        // rebuilds a plan through the same calls the planning UI makes, so every
        // rule check runs again. expects a fresh plan from the start of the turn.
        // returns false if any choice was rejected, which means the replay desynced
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

                if (!isLastTick)
                {
                    AdvancePlanningStep();
                }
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

        // rotates one step at a time the short way round, so aimStepsPerTick still applies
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

        // folds the state that matters for gameplay into one number. only has to be
        // stable on the same build, it's for catching desyncs not for security
        public int GetStateHash()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + Coord.Q;
                hash = hash * 31 + Coord.R;
                hash = hash * 31 + momentum.Q;
                hash = hash * 31 + momentum.R;
                hash = hash * 31 + (int)CurrentAimDirection;
                hash = hash * 31 + CurrentHealth;
                hash = hash * 31 + CurrentArmour;
                hash = hash * 31 + Score;
                hash = hash * 31 + _nextFireTick;

                foreach (Weapon weapon in weapons)
                {
                    hash = hash * 31 + StableHash(weapon.Data.name);
                    hash = hash * 31 + weapon.Ammo;
                }

                return hash;
            }
        }

        // string.GetHashCode isn't guaranteed to match between runs
        private static int StableHash(string text)
        {
            unchecked
            {
                int hash = 23;

                foreach (char c in text)
                {
                    hash = hash * 31 + c;
                }

                return hash;
            }
        }
    }
}
