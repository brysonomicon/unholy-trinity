using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using NaughtyAttributes;
using Nrjwolf.Tools.AttachAttributes;
using UnholyTrinity.Players;
using UnholyTrinity.Weapons;
using UnholyTrinity.Hex;
using UnholyTrinity.Tiles;
using UnholyTrinity.Helpers;
using UnholyTrinity.Turns;
using UnityEngine;

namespace UnholyTrinity.Managers
{
[RequireComponent(typeof(MovementManager))]
public class GameManager : Singleton<GameManager>
{
    #region Fields

    [field: SerializeField] public int MaxPlayers { get; private set; } = 2;

    [SerializeField] [GetComponent] private MovementManager moveManager;
    [SerializeField] [GetComponent] private PlayerSpawner playerSpawner;

    public float TickDuration => TurnManager.TickDuration;

    [MinValue(0.1f)] [MaxValue(nameof(TickDuration))]
    private float shootDuration;

    [MinValue(0.1f)] [MaxValue(nameof(TickDuration))]
    private float aimDuration;

    [SerializeField] [Min(0.1f)] private float turnStartDelay = 0.1f;

    private readonly List<Player> _players = new();

    // in registration order, so index 0 is player 1
    public IReadOnlyList<Player> Players => _players;

    [field: SerializeField] [CanBeNull] public PickupManager PickupManager { get; private set; }

    [CanBeNull]
    private PickupField LivePickups =>
        PickupManager != null ? PickupManager.Field : null;

    private readonly List<(Player shooter, Rocket rocket)> _rockets = new();

    private readonly List<(
        Player shooter,
        WeaponData Data,
        AimDirection firedAim,
        List<AimTile> firedTiles)> _beams = new();

    [CanBeNull]
    public Player CurrentPlayer =>
        TurnManager.CurrentPhase switch
        {
            TurnPhase.PlayerOne  => _players.First(),
            TurnPhase.PlayerTwo  => _players.Last(),
            TurnPhase.Resolution => null,
            _                    => throw new ArgumentOutOfRangeException()
        };

    #endregion

    #region Unity Lifecycle

    protected override void Awake()
    {
        base.Awake();
        TurnManager.NewPhaseEvent += OnPhaseChanged;
        Player.PlayerSpawned += RegisterPlayer;
        Player.DiedEvent += OnPlayerDied;
    }

    private void OnDestroy()
    {
        TurnManager.NewPhaseEvent -= OnPhaseChanged;
        Player.PlayerSpawned -= RegisterPlayer;
        Player.DiedEvent -= OnPlayerDied;
    }

    #endregion

    #region Setup

    public void ResetGame()
    {
        TurnManager.SetCurrentTick(0);
        _players.Clear();
        _rockets.Clear();
        _beams.Clear();
        TurnManager.Reset();
    }

    private void RegisterPlayer(Player player)
    {
        if (_players.Contains(player))
        {
            throw new ArgumentException(
                $"{player.gameObject.name} is already registered.");
        }

        if (_players.Count >= MaxPlayers)
        {
            throw new ArgumentOutOfRangeException(
                $"There are already {MaxPlayers} registered players.");
        }

        _players.Add(player);
        //Start the game when we get enough players.
        if (_players.Count == MaxPlayers)
        {
            TurnManager.StartGame();
        }
    }

    #endregion

    #region Resolution

    private IEnumerator ResolutionRoutine()
    {
        for (int i = 0; i < TurnManager.TicksPerTurn; i++)
        {
            TurnManager.SetCurrentTick(TurnManager.CurrentTick + 1);
            yield return ResolveTick(i);
        }

        yield return new WaitForSeconds(turnStartDelay);

        RespawnDeadPlayers();
        TurnManager.EndTurn();
    }

    private void RespawnDeadPlayers()
    {
        foreach (Player player in _players)
        {
            if (player.IsDead)
            {
                playerSpawner.Respawn(player, _players);
            }
        }
    }

    // each player gets a shoot, aim, and move "lane" with one slot per tick
    // a phase runs for every player before the next phase starts. both players
    // actions in the same phase happen at the same time. tickIndex is the slot
    // within this turn's lanes
    private IEnumerator ResolveTick(int tickIndex)
    {
        // shot -> aim -> move -> LG damage so that LG can be applied according to
        // opponent move path relative to shooter aim cone

        #region shoot phase

        yield return TurnManager.CallTick(SAMType.Shoot);
        foreach (Player player in _players)
        {
            player.GetPlannedAction(tickIndex)?.Shoot?.Invoke();
        }

        yield return new WaitForSeconds(shootDuration);
        yield return TurnManager.CallTock(SAMType.Shoot);

        #endregion

        #region aim phase

        yield return TurnManager.CallTick(SAMType.Aim);
        foreach (Player player in _players)
        {
            player.GetPlannedAction(tickIndex)?.Aim?.Invoke();
        }

        yield return new WaitForSeconds(aimDuration);
        yield return TurnManager.CallTock(SAMType.Aim);

        #endregion

        #region move phase

        yield return TurnManager.CallTick(SAMType.Move);
        // respawns come before anyone moves, so a pickup that comes back this tick can be
        // collected this tick. RespawnTicks = 1 means a pickup collected on tick N is
        // available again on tick N + 1
        if (PickupManager != null)
        {
            PickupManager.AdvanceTicks(1);
        }

        HashSet<MoveData> movingObjects = new();

        // [CB] TODO: Make a common interface for movement.
        foreach (Player player in _players)
        {
            player.BeginMovePhase();
            IEnumerator<(int, HexCoord)> playerMove =
                player.GetPlannedAction(tickIndex)?.Move.Invoke();
            if (playerMove == null)
            {
                continue;
            }

            movingObjects.Add(new MoveData(
                WithTileEffects(player, playerMove), player.gameObject));
        }

        _rockets.ForEach(rocket =>
        {
            var rocketMover = new MoveData(
                AdvanceRocket(rocket.shooter, rocket.rocket),
                rocket.rocket.gameObject);
            movingObjects.Add(rocketMover);
        });

        if (movingObjects.Count > 0)
        {
            IEnumerator movement = moveManager.HandleTick(movingObjects.ToList());
            //Resolve sub-tick
            while (movement.MoveNext())
            {
                yield return movement.Current;
                if (_players.Any(player => player.IsDead))
                {
                    continue;
                }

                //Get the players
                Player player1 = _players[0];
                Player player2 = _players[1];

                var movers = movingObjects.Where(mover => mover.BaseObject.TryGetComponent(out Player _)).ToList();
                var p1Mover = movers.FirstOrDefault(mover => mover.BaseObject == player1.gameObject);
                var p2Mover = movers.FirstOrDefault(mover => mover.BaseObject == player2.gameObject);

                //! This doesn't work if we ever increase player count; be warned if we want to work on this in the future.
                // Only continue if both cases are false
                if (!(OnSameTile() || !PlayersCrossedEdges(p1Mover, p2Mover)))
                {
                    continue;
                }

                //See if there's a difference in speed.
                if (!HasMomentumDifference(
                        player1, player2,
                        out var highMomentum, out var lowMomentum,
                        out var p1Speed))
                {
                    player1.TakeDamage(p1Speed, player2);
                    player2.TakeDamage(p1Speed, player1);
                    HexDirection? p1Dir = player1.StepDirection;
                    HexDirection? p2Dir = player2.StepDirection;

                    // Use p2Dir to mimic an impulse from player 2 to player 1.
                    if (p2Dir.HasValue && player1.TryBounce(p2Dir.Value) && p1Mover != null)
                    {
                        p1Mover.BounceTo(player1.Coord);        
                    }
                    // The opposite
                    if (p1Dir.HasValue && player2.TryBounce(p1Dir.Value) && p2Mover != null)
                    {
                        p2Mover.BounceTo(player2.Coord);        
                    }

                    if(player1.Coord == player2.Coord)
                    {
                        if (p1Dir.HasValue && player1.TryBounce(p1Dir.Value.Opposite()))
                        {
                            p1Mover?.BounceTo(player1.Coord);
                        }
                        if (player1.Coord == player2.Coord && p2Dir.HasValue && player2.TryBounce(p2Dir.Value.Opposite()))
                        {
                            p2Mover?.BounceTo(player2.Coord);
                        }
                    }
                    
                    p1Mover?.Stop();
                    p2Mover?.Stop();
                }
                //Higher momentum deals damage
                else
                {
                    lowMomentum.TakeDamage(HexCoord.Distance(HexCoord.Zero, highMomentum.Momentum), highMomentum);

                    MoveData fasterData = movingObjects.First(mover => mover.BaseObject == highMomentum.gameObject);
                    MoveData slowerData = movingObjects.FirstOrDefault(mover => mover.BaseObject == lowMomentum.gameObject);
                    HexDirection pushDir = highMomentum.Momentum.ToDirection();

                    if (lowMomentum.TryBounce(pushDir))
                    {
                        slowerData?.BounceTo(lowMomentum.Coord);
                    }
                    // target pinned
                    else if (highMomentum.TryBounce(pushDir.Opposite()))
                    {
                        fasterData?.BounceTo(highMomentum.Coord);
                    }
                    slowerData?.Stop();
                    fasterData?.Stop();
                    
                }
            }
        }

        // OnStop tile effects fire where each player ends up, including players who didn't move
        foreach (Player player in _players)
        {
            player.EndMovePhase();
            TileEffects.OnStop(player.Map, LivePickups, player.Coord,
                player);
        }

        // LG needs both players end position, so it resolves after everyone moves
        ResolveBeams();
        yield return TurnManager.CallTock(SAMType.Move);

        #endregion
    }

    private bool OnSameTile() => _players
        .GroupBy(player => player.Coord)
        .Any(group => group.Count() > 1);

    private static bool PlayersCrossedEdges([CanBeNull] MoveData p1Mover, [CanBeNull] MoveData p2Mover)
    {
        if (p1Mover == null || p2Mover == null)
        {
            return false;
        }
        return p1Mover.PreviousPos == p2Mover.CurrentPos && p2Mover.PreviousPos == p1Mover.CurrentPos;
    }

    private static bool HasMomentumDifference(Player player1, Player player2, out Player highMomentum,
        out Player lowMomentum, out int higherSpeed)
    {
        //Figure out which has higher momentum
        //3 cases. P1 > P2, P2 > P1, P1 == P2
        int p1Speed = HexCoord.Distance(HexCoord.Zero, player1.Momentum);
        int p2Speed = HexCoord.Distance(HexCoord.Zero, player2.Momentum);
        higherSpeed = p1Speed > p2Speed ? p1Speed : p2Speed;
        lowMomentum = p1Speed < p2Speed ? player1 : player2;
        highMomentum = p1Speed > p2Speed ? player1 : player2;

        //Allows the caller to ignore the returned values if the speeds are the same.
        return p1Speed != p2Speed;
    }

    // private static HexDirection? GetTravelDirection(Player player)
    // {
    //     if (player.Momentum == HexCoord.Zero)
    //     {
    //         return null;
    //     }

    //     return player.Momentum.ToDirection();
    // }

    // runs OnEnter tile effects on each hex the player enters, on the subtick they enter it, so
    // pickups vanish as the player reaches them. the first yield is where the player starts. ends
    // with 0 moves left when the move finishes, is blocked, or the player dies, so the movement
    // manager knows the player is done. a portal entrance moves the player on to its target
    private IEnumerator<(int, HexCoord)> WithTileEffects(Player player,
        IEnumerator<(int, HexCoord)> move)
    {
        if (!move.MoveNext())
        {
            yield break;
        }

        yield return move.Current;

        while (move.MoveNext())
        {
            (int remainingMoves, HexCoord entered) = move.Current;

            HexCoord endsOn = TileEffects.OnEnter(player.Map, LivePickups,
                entered, player);

            if (endsOn != entered)
            {
                player.MoveThroughPortal(endsOn);
                entered = endsOn;
            }

            yield return (remainingMoves, entered);
        }

        // a blocked move stops without saying it has no moves left
        yield return (0, player.Coord);
    }

    private bool BouncePlayer(Player player, HexDirection direction, [CanBeNull] MoveData mover)
    {
        if (!player.TryBounce(direction))
        {
            return false;
        }

        EnterBouncedHex(player, mover);        
        return true;
    }

    // moves a player back the way they came. that hex was already entered this tick,
    // so its enter effects don't fire again
    private bool StepBackPlayer(Player player, [CanBeNull] MoveData mover)
    {
        if (!player.TryStepBack())
        {
            return false;
        }

        EnterBouncedHex(player, mover);
        return true;
    }
    
    private void EnterBouncedHex(Player player, [CanBeNull] MoveData mover)
    {
        HexCoord endsOn = TileEffects.OnEnter(player.Map, LivePickups, player.Coord, player);
        if (endsOn != player.Coord)
        {
            player.MoveThroughPortal(endsOn);
        }
        mover?.BounceTo(player.Coord);           
    }

    #endregion

    #region Combat

    // damages every player standing on a hit tile. cones never include the shooter's tile
    // so players can't hit themselves with rail but can hit themselves with rocket splash
    public void ResolveShot(Player shooter, WeaponData weaponData,
        List<AimTile> aimTiles)
    {
        foreach (AimTile at in aimTiles)
        {
            foreach (Player player in _players)
            {
                if (at.Coord != player.Coord)
                {
                    continue;
                }

                int damageAmount = weaponData.GetDamage(at);

                if (damageAmount > 0)
                {
                    Debug.Log(
                        $"{shooter.name} hit {player.name} with {weaponData.DisplayName} for {damageAmount} damage");
                    player.TakeDamage(damageAmount, shooter);
                }
                else
                {
                    Debug.Log($"{shooter.name} missed");
                }
            }
        }
    }

    public void LaunchRocket(Player shooter, RocketLauncherData rocketData,
        MapManager mapManager, HexCoord target)
    {
        Rocket rocket = Instantiate(rocketData.RocketPrefab);
        rocket.Launch(rocketData, mapManager, shooter.Coord, target);
        _rockets.Add((shooter, rocket));
        Debug.Log($"{shooter.name} launched a rocket at {target}");
    }

    // advances a single rocket forward by the speed defined in the weapon data
    private IEnumerator<(int, HexCoord)> AdvanceRocket(Player shooter,
        Rocket rocket)
    {
        bool shouldDetonate = false;

        yield return (rocket.Data.Speed, rocket.Coord);

        for (int step = 0;
             step < rocket.Data.Speed && !shouldDetonate;
             step++)
        {
            rocket.StepForward();
            shouldDetonate =
                rocket.HasArrived || IsDirectHit(shooter, rocket);

            if (shouldDetonate)
            {
                DetonateRocket(shooter, rocket);
            }

            yield return (
                shouldDetonate ? 0 : rocket.Data.Speed - (step + 1),
                rocket.Coord);
        }
    }

    private bool IsDirectHit(Player shooter, Rocket rocket)
    {
        return _players.Any(player =>
            player != shooter &&
            !player.IsDead &&
            player.Coord == rocket.Coord
        );
    }

    private void DetonateRocket(Player shooter, Rocket rocket)
    {
        Debug.Log($"{shooter.name}'s rocket exploded at {rocket.Coord}");
        ResolveShot(shooter, rocket.Data, rocket.GetBlastTiles());
        _rockets.Remove((shooter, rocket));
        Destroy(rocket.gameObject);
    }

    public void StartBeam(Player shooter, WeaponData weaponData,
        AimDirection firedAim, List<AimTile> firedTiles)
    {
        _beams.Add((shooter, weaponData, firedAim, firedTiles));
    }

    // LG deals damage based on "tracking" so it needs opponent path before it's calculated.
    // shoot: the beam is created from the shooters current tile and aim
    // aim: a rotation only affects later ticks, so the beam keeps firedAim for the whole tick
    // move: both players move and the beam moves with the shooter
    // damage is then based on the average of two samples:
    // start: target's start tile in the cone as fired, just like the railgun
    // end: target's end tile in firedAim's cone from the shooter's end tile
    // this way moving in lockstep deals full damage as expected.
    // TODO with momentum: the two samples work for one hex per tick, with more
    // tiles crossed mid-tick would get skipped and players go different distances, so
    // this will need to sample both paths by a fraction of the tick
    private void ResolveBeams()
    {
        foreach ((Player shooter, WeaponData weaponData,
                     AimDirection firedAim,
                     List<AimTile> firedTiles) in _beams)
        {
            List<AimTile> endTiles =
                shooter.GetBeamTilesFromCurrentCoord(weaponData, firedAim);

            foreach (Player target in _players.Where(player =>
                         player != shooter))
            {
                float startFalloff =
                    GetFalloff(target.MoveStartCoord, firedTiles);
                float endFalloff = GetFalloff(target.Coord, endTiles);
                float averageFalloff = (startFalloff + endFalloff) / 2f;
                int damageAmount =
                    weaponData.GetDamage(new AimTile(target.Coord,
                        averageFalloff));

                if (damageAmount > 0)
                {
                    Debug.Log(
                        $"{shooter.name} hit {target.name} with {weaponData.DisplayName} for {damageAmount} damage");
                    target.TakeDamage(damageAmount, shooter);
                }
                else
                {
                    Debug.Log($"{shooter.name} missed");
                }
            }
        }

        _beams.Clear();
    }

    // tiles outside the cone count as 0, FirstOrDefault gives a default AimTile with 0 falloff
    private float GetFalloff(HexCoord coord, List<AimTile> aimTiles)
    {
        return aimTiles.FirstOrDefault(aimTile => aimTile.Coord == coord)
            .Falloff;
    }

    #endregion

    #region Event Handlers

    private void OnPhaseChanged(TurnPhase newPhase)
    {
        if (newPhase == TurnPhase.Resolution)
        {
            StartCoroutine(ResolutionRoutine());
        }
    }

    private void OnPlayerDied(Player victim, [CanBeNull] Player killer)
    {
        bool killedByOpponent = killer != null && killer != victim;
        string killerName = killer != null
            ? killer.name
            : "the map";
        Debug.Log($"{victim.name} was killed by {killerName}");

        if (killedByOpponent)
        {
            killer.AddScore(1);
        }
        else // killed by self or map
        {
            victim.AddScore(-1);
        }
    }

    #endregion
}
}