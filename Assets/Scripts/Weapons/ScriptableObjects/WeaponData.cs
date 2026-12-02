using System;
using System.Collections.Generic;
using FMODUnity;
using UnholyTrinity.Audio;
using UnholyTrinity.Hex;
using UnityEngine;

namespace UnholyTrinity.Weapons
{
    public abstract class WeaponData : ScriptableObject
    {
        private static readonly HexLayout AngleLayout = new HexLayout(HexOrientation.PointyTop, 1f, Vector3.zero);

        [Header("Properties")]
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField] public Sprite Icon { get; private set; }
        [field: SerializeField] public int MaxAmmo { get; private set; } = 10;
        [field: SerializeField] public int PickupAmmo { get; private set; } = 5;
        [field: SerializeField][Min(1)] public int TickCost { get; private set; } = 1;
        [field: SerializeField][Min(0)] public int Cooldown { get; private set; }

        protected abstract WeaponType Type { get; }
        //[CB] Needs to be serialized so we can be sure it exists in memory for this to use.
        [SerializeField] private FmodEvents audioEvents;
        public EventReference WeaponAudioEvent { get; private set; }

        // rocket launcher needs to target a specific tile so it will override this
        public virtual bool RequiresTarget => false;
        // LG overrides this so its damage resolves after the move phase
        public virtual bool IsContinuous => false;

        [Header("Aim Cone")]
        [SerializeField] private float[] tierMaxAngles = { 1f, 20f, 30f };
        [SerializeField] private float[] tierFalloff = { 1f, 0.66f, 0.33f };

        private void OnEnable()
        {
            WeaponAudioEvent = Type switch
            {
                WeaponType.Rail           => audioEvents.Rail,
                WeaponType.RocketLauncher => audioEvents.RocketLauncher,
                WeaponType.Lightning      => audioEvents.Lightning,
                _                         => throw new ArgumentOutOfRangeException()
            };
        }

        public virtual List<AimTile> GetAimTiles(HexMap map, HexCoord origin, AimDirection direction)
        {
            List<AimTile> aimTiles = new List<AimTile>();
            Vector3 aim = AngleLayout.HexToWorld(direction.ToOffset());

            foreach (HexTile tile in map.Tiles)
            {
                if (tile.Coord == origin ||
                    tile.BlocksLineOfFire ||
                    !IsInRange(origin, tile.Coord))
                {
                    continue;
                }

                float angle = Vector3.Angle(aim, AngleLayout.HexToWorld(tile.Coord - origin));
                int tier = GetTier(angle);

                if (tier < 0 ||
                    !ShotTracer.HasLineOfSight(map, origin, tile.Coord))
                {
                    continue;
                }

                aimTiles.Add(new AimTile(tile.Coord, tierFalloff[tier]));
            }

            return aimTiles;
        }

        public abstract int GetDamage(AimTile aimTile);

        // weapons reach anything in line of sight unless they override this
        protected virtual bool IsInRange(HexCoord origin, HexCoord target)
        {
            return true;
        }

        private int GetTier(float angle)
        {
            for (int i = 0; i < tierMaxAngles.Length; i++)
            {
                if (angle <= tierMaxAngles[i])
                {
                    return i;
                }
            }

            return -1;
        }
    }
}

