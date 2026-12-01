using System;
using UnholyTrinity.Helpers;
using UnholyTrinity.Managers;
using UnholyTrinity.Players;
using UnholyTrinity.Turns;
using UnityEngine;

namespace UnholyTrinity.Replays
{
    // owns the match record. records every turn's plans to disk as the match is played,
    // so the file is both a replay and an autosave. playback will live here too
    public class ReplayManager : Singleton<ReplayManager>
    {
        [SerializeField] private bool recordMatches = true;

        private MatchRecord _record;
        private string _path;

        public MatchRecord Record => _record;

        private void OnEnable()
        {
            TurnManager.NewPhaseEvent += OnNewPhase;
            TurnManager.TurnEndEvent += OnTurnEnd;
        }

        private void OnDisable()
        {
            TurnManager.NewPhaseEvent -= OnNewPhase;
            TurnManager.TurnEndEvent -= OnTurnEnd;
        }

        // PlayerSpawner.Start has already run ResetGame, so the seed is set
        private void Start()
        {
            if (!recordMatches)
            {
                return;
            }

            string mapId = MapManager.Instance.Definition.name;

            _record = new MatchRecord
            {
                MapId = mapId,
                Seed = UnholyRandomness.Seed,
            };
            _path = ReplayStorage.NewFilePath(mapId);

            ReplayStorage.PruneOldFiles();
            Debug.Log($"Recording match to {_path}");
        }

        // plans are locked once resolution starts, so both players plans are saved
        // here. a crash during resolution still keeps the turn
        private void OnNewPhase(TurnPhase phase)
        {
            if (_record == null || phase != TurnPhase.Resolution)
            {
                return;
            }

            TurnRecord turn = new();

            foreach (Player player in GameManager.Instance.Players)
            {
                turn.Players.Add(player.ToPlanRecord());
            }

            _record.Turns.Add(turn);
            Save();
        }

        // fires after resolution and respawns, before plans are cleared
        private void OnTurnEnd()
        {
            if (_record == null || _record.Turns.Count == 0)
            {
                return;
            }

            _record.Turns[^1].StateHash = GetStateHash();
            Save();
        }

        public static int GetStateHash()
        {
            unchecked
            {
                int hash = TurnManager.CurrentTick;

                foreach (Player player in GameManager.Instance.Players)
                {
                    hash = hash * 31 + player.GetStateHash();
                }

                return hash;
            }
        }

        private void Save()
        {
            try
            {
                ReplayStorage.Save(_record, _path);
            }
            catch (Exception e)
            {
                // a failed save shouldn't stop the match
                Debug.LogWarning($"Couldn't save match record: {e.Message}");
            }
        }
    }
}
