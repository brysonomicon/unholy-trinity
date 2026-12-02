using System.Collections.Generic;
using TMPro;
using UnholyTrinity.Hex;
using UnholyTrinity.Managers;
using UnholyTrinity.Players;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class VictoryPanel : MonoBehaviour
{
    [SerializeField] private PanelSelection panel;
    [SerializeField] private TMP_Text winnerText;
    [SerializeField] private TMP_Text scoresText;
    [SerializeField] private Button playAgainButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private string mainMenuScene = "TitleScreenScene";

    private void Awake()
    {
        GameManager.MatchEndedEvent += OnMatchEnded;
        playAgainButton.onClick.AddListener(PlayAgain);
        mainMenuButton.onClick.AddListener(ReturnToMainMenu);
        panel.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        GameManager.MatchEndedEvent -= OnMatchEnded;
    }

    private void OnMatchEnded(Player winner)
    {
        winnerText.text = $"PLAYER {(int)winner.turnPhase + 1} WINS";
        scoresText.text = GetScoresText(GameManager.Instance.Players);
        panel.Open();
    }

    private static string GetScoresText(IReadOnlyList<Player> players)
    {
        List<string> lines = new();
        foreach (Player player in players)
        {
            lines.Add($"PLAYER {(int)player.turnPhase + 1}   {player.Score} FRAGS");
        }

        return string.Join(System.Environment.NewLine, lines);
    }

    private void PlayAgain()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void ReturnToMainMenu()
    {
        SelectedMap.Clear();
        SceneManager.LoadScene(mainMenuScene);
    }
}
