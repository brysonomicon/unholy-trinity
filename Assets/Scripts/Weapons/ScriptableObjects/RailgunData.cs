using UnholyTrinity.Audio;
using UnholyTrinity.Helpers;
using UnityEngine;

namespace UnholyTrinity.Weapons
{
    [CreateAssetMenu(fileName = "RailgunData", menuName = "Unholy Trinity/RailgunData")]
    public class RailgunData : WeaponData
    {
        public override WeaponType Type => WeaponType.Rail;
        [SerializeField][Min(0)] private int damage = 80;

        public override int GetDamage(AimTile aimTile)
        {
            bool shotHit = UnholyRandomness.Value <=aimTile.Falloff;

            if (shotHit)
            {
                return damage;
            }

            return 0;
        }
    }
}
