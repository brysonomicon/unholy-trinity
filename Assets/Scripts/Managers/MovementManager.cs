using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using UnholyTrinity.Helpers;
using UnholyTrinity.Turns;
using UnityEngine;

namespace UnholyTrinity.Managers
{
[RequireComponent(typeof(GameManager))]
public class MovementManager : Singleton<MovementManager>
{
    private float TickDuration => TurnManager.TickDuration;

    [SerializeField] [Min(0.1f)] [MaxValue(nameof(TickDuration))]
    private float moveDurationSec;

    public IEnumerator HandleTick(List<MoveData> movingObjects)
    {
        float maxSpeed = movingObjects.Max(mover => mover.RemainingMoves);

        for (int i = 0; i < movingObjects.Count; i++)
        {
            MoveData mover = movingObjects[i];
            mover.SetBaseRatio(mover.RemainingMoves / maxSpeed);
            movingObjects[i] = mover;
        }

        var delay = new WaitForSeconds(moveDurationSec / maxSpeed);
        while (movingObjects.Any(mover => mover.CanMove))
        {
            //Check if each thing can move; if they can, move them
            foreach (var mover in movingObjects.Where(mover => mover.CanMove))
            {
                mover.IncrementRatio();
                if (!mover.ShouldMove)
                {
                    continue;
                }

                mover.MoveNext();
            }

            yield return delay;
        }
    }
}
}