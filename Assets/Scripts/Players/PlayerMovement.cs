using System.Collections.Generic;
using NaughtyAttributes;
using UnholyTrinity.Helpers;
using UnholyTrinity.Hex;
using UnityEngine;

namespace UnholyTrinity.Players
{
public partial class Player
{
    [Header("Movement")] [SerializeField, Min(1)]
    private int baseMomentumMax = 1;

    [SerializeField, MinValue("baseMomentumMax")]
    private int aimMomentumMax;

    [SerializeField] [Min(1)] private int momentumGainPerTick = 1;

    [field: SerializeField]
    [Tooltip("Used to display where the player will be during the turn.")]
    public HexCoord Coord { get; private set; }
    
    public HexCoord Momentum {get; private set;} = new(0, 0);

    public HexDirection? StepDirection { get; private set; }

    // momentum from the end of the previous planned tick from the planning model
    // lastMomentum only updated once per turn and didn't work for calculating momentum
    // between ticks
    private HexCoord PreviousPlannedMomentum =>
        GetPlannedMomentum(_plannedActions.Count - 1);
    // [SerializeField] private HexCoord lastMomentum = new(0, 0);

    #region Planning

    // where the player stands after the first tickCount planned ticks, 0 = real coord
    private HexCoord GetPlannedCoord(int tickCount)
    {
        HexCoord plannedCoord = Coord;

        for (int i = 0; i < tickCount; i++)
        {
            plannedCoord = GetMoveEnd(plannedCoord,
                _plannedActions[i].PlannedMove);
        }

        return plannedCoord;
    }

    // a tick can hold a bunch of steps instead of one tile per tick, so this works out where
    // they end without touching the real state. it stops at the first blocked hex so the plan
    // shows the same result ResolveMove will execute at resolution
    private HexCoord GetMoveEnd(HexCoord start, List<HexDirection> steps)
    {
        HexCoord current = start;
        bool blocked = false;

        for (int i = 0; i < steps.Count && !blocked; i++)
        {
            HexCoord next = GetStepDestination(current, steps[i]);
            blocked = next == current;
            current = blocked ? next : _mapManager.Map.ThroughPortal(next);
        }

        return current;
    }

    // only records the choice on this ticks action, ProjectPlan handles showing it,
    // so planning no longer runs ResolveMove or change Coord which is real state that
    // planning shouldn't touch
    public void PlanMove(HexDirection? direction)
    {
        if (PlanningStep != SAMType.Move)
        {
            return;
        }

        PlanningAction.PlannedDirection = direction;
        UpdatePlannedMove();
        ProjectPlan();
    }

    private void UpdatePlannedMove()
    {
        HexDirection? direction = PlanningAction.PlannedDirection;

        //Don't change momentum if holding
        HexCoord plannedMomentum = direction.HasValue
            ? UpdatePlannedMomentum(direction.Value)
            : HexCoord.Zero;

        HexCoord start = GetPlannedCoord(_plannedActions.Count - 1);
        List<HexDirection> steps = GetStepListFromMomentum(start, plannedMomentum);

        PlanningAction.PlannedLaunchMomentum = plannedMomentum;

        // portals, boosts and walls on the way change the rest of the move and the momentum.
        // it's baked into the plan here so the preview, the next tick's planning and
        // resolution all agree
        _mapManager.Map.WalkPlannedMove(start, steps, ref plannedMomentum,
            out HexCoord? wallHit, out int impactSpeed);

        PlanningAction.PlannedMomentum = plannedMomentum;
        PlanningAction.PlannedMove = steps;
        PlanningAction.PlannedWallHit = wallHit;
        PlanningAction.PlannedImpactSpeed = impactSpeed;
    }

    private HexCoord UpdatePlannedMomentum(HexDirection direction)
    {
        int previousSpeed =
            HexCoord.Distance(HexCoord.Zero, PreviousPlannedMomentum);
        bool isMoving = previousSpeed > 0;

        // reads this ticks planned aim because aim resolves before move. only even aims line
        // up exactly with a hex direction, so a diagonal aim never count as looking that way
        bool isAimingAlongMove =
            (int)PlanningAction.PlannedAim == (int)direction * 2;
        bool isSameDirection = isMoving &&
                               PreviousPlannedMomentum.ToDirection() ==
                               direction;
        bool isReversing = isMoving &&
                           PreviousPlannedMomentum.ToDirection()
                               .Opposite() == direction;

        int speed = baseMomentumMax;

        if (isMoving && isAimingAlongMove && !isReversing)
        {
            speed = Mathf.Min(previousSpeed + momentumGainPerTick,
                aimMomentumMax);
        }
        else if (isSameDirection)
        {
            speed = previousSpeed;
        }

        return direction.ToOffset() * speed;
    }

    // momentum after the first tickCount planned ticks, 0 = real momentum
    // same thing as GetPlannedAim, so each tick builds on the one before
    private HexCoord GetPlannedMomentum(int tickCount)
    {
        return tickCount > 0
            ? _plannedActions[tickCount - 1].PlannedMomentum
            : Momentum;
    }

    // takes its start and momentum as inputs so each tick can be planned from the
    // planning model, instead of reading real state of Coord and momentum
    private static List<HexDirection> GetStepListFromMomentum(
        HexCoord start, HexCoord plannedMomentum)
    {
        var target = start + plannedMomentum;

        List<HexDirection> directions = new List<HexDirection>();

        if (target == start)
        {
            return directions;
        }

        List<HexCoord> stepList = start.LineTo(target);

        for (int i = 0; i < stepList.Count - 1; i++)
        {
            HexDirection next = stepList[i].DirectionTo(stepList[i + 1]);
            directions.Add(next);
        }

        return directions;
    }

    // the move reached its planned end without a collision, so its end momentum is real now
    public void FinishMove(UnholyAction action)
    {
        Momentum = action.PlannedMomentum;
    }

    public void ClearMomentum()
    {
        Momentum = HexCoord.Zero;
    }

    #endregion

    #region Resolution

    // takes the tick's own action because PlanningAction is always the last planned tick by
    // the time resolution happens. this is now the only place where Coord and momentum change,
    // and it records each hex entered in tickMovePath, which replaces what Step was doing on
    // aiming_weapons
    private IEnumerator<(int, HexCoord)> ResolveMove(UnholyAction action)
    {
        HexCoord current = Coord;
        // the planned momentum from the planning model becomes the real momentum now
        // that resolution is happening
        Momentum = action.PlannedLaunchMomentum;
        //First, tell the system how many steps we plan to take, and where we start
        // This lets the system know our intent.
        yield return (action.PlannedMove.Count, current);

        //Then iterate through the steps
        for (int i = 0; i < action.PlannedMove.Count; i++)
        {
            if (IsDead)
            {
                yield break;
            }

            var direction = action.PlannedMove[i];
            //If, for some reason, we can't move any more,
            //break out and exit the coroutine.
            if (!TryStep(direction, out current))
            {
                break;
            }

            Coord = current;
            StepDirection = direction;
            _tickMovePath.Add(Coord);
            LerpToCoord(Coord);
            //Otherwise, tell the system how many more steps there are,
            //and where we currently expect to be.
            yield return (action.PlannedMove.Count - i - 1, current);
        }
    }

    private bool TryStep(HexDirection direction, out HexCoord next)
    {
        next = GetStepDestination(Coord, direction);

        return next != Coord;
    }

    // pushes the player one hex outside their planned move, used by melee bounces.
    // returns false and stays put if that hex isn't walkable
    public bool TryBounce(HexDirection direction)
    {
        if (IsDead)
        {
            return false;
        }
        if (!TryStep(direction, out HexCoord next))
        {
            return false;
        }

        Coord = next;
        _tickMovePath.Add(Coord);
        LerpToCoord(Coord);
        return true;
    }

    // reverses one hex on a tick
    public bool TryStepBack()
    {
        if (IsDead || _tickMovePath.Count == 0)
        {
            return false;
        }
        
        // -2 and -1 for the previous hex in the path
        for (int i = _tickMovePath.Count - 2; i >= -1; i--)
        {
            HexCoord previous = i >= 0 ? _tickMovePath[i] : MoveStartCoord;
            bool isPortalEntrance = _mapManager.Map.ThroughPortal(previous) != previous;
            if (previous == Coord || isPortalEntrance)
            {
                continue;
            }
            Coord = previous;
            _tickMovePath.RemoveRange(i + 1, _tickMovePath.Count - (i + 1));
            LerpToCoord(Coord);
            return true;
        }
    
        return false;
    }

    private HexCoord GetStepDestination(HexCoord from,
        HexDirection direction)
    {
        HexCoord next = from.Neighbor(direction);
        return _mapManager.Map.IsWalkable(next)
            ? next
            : from;
    }

    #endregion
}
}