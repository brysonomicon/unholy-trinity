using System;
using System.Collections.Generic;
using UnholyTrinity.Hex;
using UnholyTrinity.Players;
using UnholyTrinity.Turns;
using UnholyTrinity.Weapons;
using UnityEngine;

namespace UnholyTrinity.Managers
{
// ensures it runs before camera and UI so players exist
// by the time they ask for them, but after map exists
[DefaultExecutionOrder(-50)]
public class PlayerSpawner : MonoBehaviour
{
    [Serializable]
    private struct SpawnPoint
    {
        [field: SerializeField] public HexCoord Coord { get; private set; }

        [field: SerializeField]
        [field: Tooltip("A0 = east, each step is 30 degree CCW. A3 = north, A6 = west, A9 = south")]
        public AimDirection Aim { get; private set; }
    }

    [SerializeField] private Player playerPrefab;

    // read from the loaded map in Start
    // [0] is player 1's start, [1] is player 2's start. every point is used after that
    private IReadOnlyList<HexMapDefinition.SpawnPoint> _spawnPoints;

    private void Start()
    {
        GameManager manager = GameManager.Instance;
        MapManager mapManager = MapManager.Instance;
        manager.ResetGame();

        _spawnPoints = mapManager.Definition.SpawnPoints;

        if (_spawnPoints.Count < manager.MaxPlayers)
        {
            throw new InvalidOperationException(
                $"Map '{mapManager.Definition.name}' has {_spawnPoints.Count} spawn points but needs at least {manager.MaxPlayers}."
            );
        }

        for (int i = 0; i < manager.MaxPlayers; i++)
        {
            Player spawnedPlayer = Instantiate(playerPrefab);
            spawnedPlayer.turnPhase = i switch
            {
                0 => TurnPhase.PlayerOne,
                1 => TurnPhase.PlayerTwo,
                _ => throw new ArgumentException("Need additional turn phases for more players!")
            };
            spawnedPlayer.name = $"Player {i + 1}";
            spawnedPlayer.Initialize(mapManager, _spawnPoints[i].Coord, ToAimDirection(_spawnPoints[i].Facing));
        }
    }

    public void Respawn(Player deadPlayer, IReadOnlyList<Player> players)
    {
        HexMapDefinition.SpawnPoint bestSpawnPoint = _spawnPoints[0];
        int bestDistance = -1;

        foreach (HexMapDefinition.SpawnPoint sp in _spawnPoints)
        {
            int distanceToNearestPlayer = int.MaxValue;

            foreach (Player other in players)
            {
                if (other == deadPlayer || other.IsDead)
                {
                    continue;
                }

                int distance = sp.Coord.DistanceTo(other.Coord);
                distanceToNearestPlayer = Mathf.Min(distanceToNearestPlayer, distance);
            }

            if (distanceToNearestPlayer > bestDistance)
            {
                bestDistance = distanceToNearestPlayer;
                bestSpawnPoint = sp;
            }
        }

        deadPlayer.Respawn(bestSpawnPoint.Coord, ToAimDirection(bestSpawnPoint.Facing));
    }

    private static AimDirection ToAimDirection(HexDirection facing)
    {
        return (AimDirection)((int)facing * 2);
    }
}
}