using System;
using System.Collections;
using TMPro;
using UnholyTrinity.Helpers;
using UnholyTrinity.Hex;
using UnholyTrinity.Managers;
using UnholyTrinity.Players;
using UnholyTrinity.Turns;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnholyTrinity.Replays
{
    public class ReplayManager : Singleton<ReplayManager>
    {
        [SerializeField] private bool recordMatches = true;

        [Tooltip("Time scale while a replay plays.")]
        [SerializeField, Min(0.1f)] private float replaySpeed = 2f;

        [Tooltip("Optional. Shows replay progress.")]
        [SerializeField] private TMP_Text replayLabel;

        public static bool IsReplaying { get; private set; }

        public static event Action<bool> ReplayModeChanged;

        private MatchRecord _record;
        private string _path;

        private int _replayTurn;

        public MatchRecord Record => _record;

        protected override void Awake()
        {
            base.Awake();

            if (!ReplaySession.IsActive)
            {
                return;
            }

            MatchRecord pending = ReplaySession.Pending;
            string path = ReplaySession.FilePath;
            ReplaySession.Clear();

            if (SelectedMap.Definition == null || SelectedMap.Definition.name != pending.MapId)
            {
                Debug.LogError($"Replay is for map {pending.MapId} but {SelectedMap.Definition?.name ?? "none"} is selected, playing live instead");
                return;
            }

            _record = pending;
            _path = path;
            _replayTurn = 0;
            IsReplaying = true;            
        }

        private void OnEnable()
        {
            TurnManager.NewPhaseEvent += OnNewPhase;
            TurnManager.TurnEndEvent += OnTurnEnd;
            GameManager.MatchEndedEvent += OnMatchEnded;
        }

        private void OnDisable()
        {
            TurnManager.NewPhaseEvent -= OnNewPhase;
            TurnManager.TurnEndEvent -= OnTurnEnd;
            GameManager.MatchEndedEvent -= OnMatchEnded;
        }

        private void OnDestroy()
        {
            if (Instance != this || !IsReplaying)
            {
                return;
            }

            IsReplaying = false;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            string mapId = MapManager.Instance.Definition.name;

            if (IsReplaying)
            {
                StartReplay(mapId);
                return;
            }

            SetLabel(null);

            if (!recordMatches)
            {
                return;
            }

            _record = new MatchRecord
            {
                MapId = mapId,
            };
            _path = ReplayStorage.NewFilePath(mapId);

            ReplayStorage.PruneOldFiles();
            Debug.Log($"Recording match to {_path}");
        }

        #region Playback

        private void StartReplay(string loadedMapId)
        {
            if (_record.MapId != loadedMapId)
            {
                Debug.LogError($"Replay is for map {_record.MapId} but {loadedMapId} is loaded, playing live instead");
                _record = null;
                FinishReplay();
                return;
            }

            Debug.Log($"Replaying {_record.Turns.Count} turns from {_path}, seed {_record.Seed}");
            Time.timeScale = replaySpeed;
            ReplayModeChanged?.Invoke(true);
            UpdateReplayLabel();

            if (_record.Turns.Count == 0)
            {
                FinishReplay();
            }
        }

        private IEnumerator PlayRecordedPlan(TurnPhase phase)
        {
            yield return null;

            if (!IsReplaying || _record == null || _replayTurn >= _record.Turns.Count)
            {
                yield break;
            }

            int playerIndex = phase == TurnPhase.PlayerOne ? 0 : 1;
            TurnRecord turn = _record.Turns[_replayTurn];
            Player player = GameManager.Instance.CurrentPlayer;

            if (playerIndex < turn.Players.Count &&
                !player.ApplyPlanRecord(turn.Players[playerIndex]))
            {
                Debug.LogWarning($"Replay desync: {player.name}'s plan on turn {_replayTurn + 1} was rejected");
            }

            TurnManager.EndTurn();
        }

        private void CheckStateHash(TurnRecord turn)
        {
            int hash = GetStateHash();

            if (!turn.Resolved)
            {
                turn.Resolved = true;
                turn.StateHash = hash;
                Save();
            }
            else if (turn.StateHash != hash)
            {
                Debug.LogWarning($"Replay desync after turn {_replayTurn + 1}: state hash {hash}, recorded {turn.StateHash}");
            }
        }

        private void FinishReplay()
        {
            Time.timeScale = 1f;

            if (_record != null && _record.Complete)
            {
                Debug.Log("Replay finished");
                SetLabel("Replay finished");
                return;
            }

            Debug.Log("Replay caught up, continuing live");
            IsReplaying = false;
            SetLabel(null);
            ReplayModeChanged?.Invoke(false);
        }

        private void UpdateReplayLabel()
        {
            SetLabel($"REPLAY  turn {Mathf.Min(_replayTurn + 1, _record.Turns.Count)}/{_record.Turns.Count}");
        }

        private void SetLabel(string text)
        {
            if (replayLabel == null)
            {
                return;
            }

            replayLabel.gameObject.SetActive(text != null);
            replayLabel.text = text ?? "";
        }

        [ContextMenu("Replay This Match")]
        private void ReplayThisMatch()
        {
            if (!Application.isPlaying || _record == null || _record.Turns.Count == 0)
            {
                Debug.LogWarning("Nothing recorded yet");
                return;
            }

            MatchRecord saved = ReplayStorage.Load(_path);

            if (saved == null)
            {
                return;
            }

            SelectedMap.Set(MapManager.Instance.Definition);
            ReplaySession.Set(saved, _path);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        #endregion

        #region Turn events

        private void OnNewPhase(TurnPhase phase)
        {
            if (_record == null)
            {
                return;
            }

            if (IsReplaying)
            {
                if (phase != TurnPhase.Resolution && _replayTurn < _record.Turns.Count)
                {
                    StartCoroutine(PlayRecordedPlan(phase));
                }

                return;
            }

            if (phase == TurnPhase.Resolution)
            {
                TurnRecord turn = new();

                foreach (Player player in GameManager.Instance.Players)
                {
                    turn.Players.Add(player.ToPlanRecord());
                }

                if (_record.Turns.Count == 0)
                {
                    // record the seed on the first turn, so replays can be deterministic and avoid race conditions
                    _record.Seed = UnholyRandomness.Seed;
                }

                _record.Turns.Add(turn);
                Save();
            }
        }

        private void OnTurnEnd()
        {
            if (_record == null || _record.Turns.Count == 0)
            {
                return;
            }

            if (IsReplaying)
            {
                CheckStateHash(_record.Turns[_replayTurn]);
                _replayTurn++;

                if (_replayTurn >= _record.Turns.Count)
                {
                    FinishReplay();
                }
                else
                {
                    UpdateReplayLabel();
                }

                return;
            }

            TurnRecord turn = _record.Turns[^1];
            CheckStateHash(_record.Turns[^1]);
        }

        private void OnMatchEnded(Player winner)
        {
            if (_record == null || _record.Turns.Count == 0)
            {
                return;
            }

            _record.Complete = true;

            if (IsReplaying)
            {
                CheckStateHash(_record.Turns[_replayTurn]);
                FinishReplay();
                return;
            }

            CheckStateHash(_record.Turns[^1]);
        }

        #endregion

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
                Debug.LogWarning($"Couldn't save match record: {e.Message}");
            }
        }
    }
}
