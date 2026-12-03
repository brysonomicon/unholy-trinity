using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnholyTrinity.Audio;
using UnholyTrinity.Managers;
using UnholyTrinity.Players;
using UnholyTrinity.Turns;
using UnityEngine;
using UnityEngine.Rendering;

// shows each player's health and armour.
public class PlayerStatsHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text playerOneText;
    [SerializeField] private TMP_Text playerTwoText;
    private Tuple<Player, int> _killstreak;

    private void Awake()
    {
        Player.HealthChangedEvent += OnHealthChanged;
        Player.PlanForecastChangedEvent += OnHealthChanged;
        Player.ScoreChangedEvent += OnScoreChanged;
        // fires once every player has registered, so it also fills in the starting values
        TurnManager.NewPhaseEvent += OnNewPhase;
    }

    private void Start()
    {
        Refresh();
    }

    private void OnDestroy()
    {
        Player.HealthChangedEvent -= OnHealthChanged;
        Player.PlanForecastChangedEvent -= OnHealthChanged;
        Player.ScoreChangedEvent -= OnScoreChanged;
        TurnManager.NewPhaseEvent -= OnNewPhase;
    }

    private void OnHealthChanged(Player _) => Refresh();

    private void OnScoreChanged(Player play)
    {
        _killstreak ??= new Tuple<Player, int>(play, 1);

        if (_killstreak.Item1 == play)
        {
            int newStreak = _killstreak.Item2 + 1;
            _killstreak = new Tuple<Player, int>(play, newStreak);
        }
        else
        {
            _killstreak = new Tuple<Player, int>(play, 1);
        }

        Refresh();
        IReadOnlyList<Player> players = GameManager.Instance.Players;
        int p1Score = players[0].Score;
        int p2Score = players[1].Score;
        if (IsFirstFrag(p1Score, p2Score))
        {
            const AchievementType type = AchievementType.FirstFrag;
            AudioManager.PlayOneShot(
                FmodEvents.Instance.Announcer.Achievement,
                gameObject,
                AnnouncerParameterNames.k_Achievement,
                type.ToString()
            );
            return;
        }

        if (_killstreak.Item2 > 2)
        {
            PlayMultikillSfx();
            return;
        }

        int highestFrag = Mathf.Max(p1Score, p2Score);
        bool equalFrags = p1Score == p2Score;
        int remaining = GameManager.Instance.FragLimit - highestFrag;
        if (!equalFrags && remaining < 4)
        {
            PlayRemainingFragSfx(remaining);
        }
    }

    private void PlayRemainingFragSfx(int remaining)
    {
        FragRemaining type = remaining switch
        {
            1 => FragRemaining.One,
            2 => FragRemaining.Two,
            3 => FragRemaining.Three,
            _ => FragRemaining.Three
        };

        AudioManager.PlayOneShot(
            FmodEvents.Instance.Announcer.FragRemaining,
            gameObject,
            AnnouncerParameterNames.k_FragRemaining,
            type.ToString()
        );
    }

    private void PlayMultikillSfx()
    {
        AchievementType type = AchievementType.DoubleKill;
        switch (_killstreak.Item2)
        {
            case 2:
                type = AchievementType.DoubleKill;
                break;
            case 3:
                type = AchievementType.TripleKill;
                break;
            case 4:
                type = AchievementType.QuadKill;
                break;
            default:
            {
                if (_killstreak.Item2 == GameManager.Instance.FragLimit)
                {
                    type = AchievementType.Perfect;
                }

                break;
            }
        }

        AudioManager.PlayOneShot(
            FmodEvents.Instance.Announcer.Achievement,
            gameObject,
            AnnouncerParameterNames.k_Achievement,
            type.ToString());
    }

    private static bool IsFirstFrag(int p1Score, int p2Score) =>
        (p1Score == 0 && p2Score == 1) || (p1Score == 1 && p2Score == 0);

    private void OnNewPhase(TurnPhase _) => Refresh();

    private void Refresh()
    {
        IReadOnlyList<Player> players = GameManager.Instance != null ? GameManager.Instance.Players : null;
        SetText(playerOneText, players, 0);
        SetText(playerTwoText, players, 1);
    }

    private static void SetText(TMP_Text text, IReadOnlyList<Player> players, int index)
    {
        if (text == null)
        {
            return;
        }

        if (players == null || index >= players.Count || players[index] == null)
        {
            text.text = string.Empty;
            return;
        }

        Player player = players[index];
        Player.PlanForecast forecast = player.CurrentForecast;

        // while planning, the change the plan is expected to make by its last tick, e.g. "(+25)"
        string healthChange = forecast != null ? FormatChange(forecast.Health - player.CurrentHealth) : string.Empty;
        string armourChange = forecast != null ? FormatChange(forecast.Armour - player.CurrentArmour) : string.Empty;

        text.text = $"{player.name.ToUpperInvariant()}  FRAGS  {player.Score}{System.Environment.NewLine}" +
                    $"HP {player.CurrentHealth}/{player.MaxHealth}{healthChange}{System.Environment.NewLine}" +
                    $"AR {player.CurrentArmour}/{player.MaxArmour}{armourChange}";
    }

    // " (+25)" or " (-10)", and nothing when there's no change
    private static string FormatChange(int change)
    {
        return change == 0 ? string.Empty : $" ({change:+0;-0})";
    }
}