using System.Collections.Generic;
using System.IO;
using UnholyTrinity.Replays;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ReplaySelectMenu : MonoBehaviour
{
    [SerializeField] ReplayMenu replayMenu;
    [SerializeField] ReplayCard cardPrefab;
    [SerializeField] RectTransform content;
    [SerializeField] Button selectButton;

    readonly List<ReplayCard> cards = new List<ReplayCard>();
    ReplayCard picked;

    void Awake()
    {
        if (selectButton)
        {
            selectButton.onClick.AddListener(ConfirmPicked);
        }
    }

    void OnEnable()
    {
        BuildCards();

        ReplayCard start = cards.Find(card => card.interactable);
        Pick(start);
        if (start && EventSystem.current)
        {
            EventSystem.current.SetSelectedGameObject(start.gameObject);
        }
    }

    void BuildCards()
    {
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Destroy(content.GetChild(i).gameObject);
        }
        cards.Clear();
        picked = null;

        if (!replayMenu || !cardPrefab)
        {
            return;
        }

        foreach (string path in ReplayStorage.ListFiles())
        {
            MatchRecord record = ReplayStorage.Load(path);

            if (record == null)
            {
                continue;
            }

            ReplayCard card = Instantiate(cardPrefab, content);
            card.Setup(record, path, replayMenu.FindThumbnail(record.MapId), Caption(record, path),
                Pick, Confirm);
            card.interactable = replayMenu.CanPlay(record);
            cards.Add(card);
        }
    }

    static string Caption(MatchRecord record, string path)
    {
        string when = File.GetLastWriteTime(path).ToString("MMM d  HH:mm");
        string state = record.Complete ? "finished" : "unfinished";
        string turns = record.Turns.Count == 1 ? "turn" : "turns";
        return $"{record.MapId}\n{when}\n{record.Turns.Count} {turns}, {state}";
    }

    void Pick(ReplayCard card)
    {
        if (picked == card)
        {
            return;
        }
        if (picked)
        {
            picked.SetPicked(false);
        }
        picked = card;
        if (picked)
        {
            picked.SetPicked(true);
        }
        if (selectButton)
        {
            selectButton.interactable = picked != null;
        }
    }

    void Confirm(ReplayCard card)
    {
        Pick(card);
        ConfirmPicked();
    }

    public void ConfirmPicked()
    {
        if (!picked || !replayMenu)
        {
            return;
        }

        replayMenu.Play(picked.Record, picked.Path);
    }
}
