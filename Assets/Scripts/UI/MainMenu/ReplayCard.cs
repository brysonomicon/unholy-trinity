using System;
using TMPro;
using UnholyTrinity.Replays;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ReplayCard : Selectable, IPointerClickHandler, ISubmitHandler
{
    [SerializeField] Image thumbnail;
    [SerializeField] TMP_Text label;
    [SerializeField] GameObject pickedIndicator;

    public MatchRecord Record { get; private set; }
    public string Path { get; private set; }

    Action<ReplayCard> onPicked;
    Action<ReplayCard> onConfirmed;

    public void Setup(MatchRecord record, string path, Sprite mapThumbnail, string caption,
        Action<ReplayCard> picked, Action<ReplayCard> confirmed)
    {
        Record = record;
        Path = path;
        onPicked = picked;
        onConfirmed = confirmed;

        if (thumbnail)
        {
            thumbnail.sprite = mapThumbnail;
            thumbnail.enabled = mapThumbnail != null;
        }
        if (label)
        {
            label.text = caption;
        }
        SetPicked(false);
    }

    public void SetPicked(bool picked)
    {
        if (pickedIndicator)
        {
            pickedIndicator.SetActive(picked);
        }
    }

    public override void OnSelect(BaseEventData eventData)
    {
        base.OnSelect(eventData);
        onPicked?.Invoke(this);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!IsInteractable() || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }
        if (eventData.clickCount >= 2)
        {
            onConfirmed?.Invoke(this);
        }
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (!IsInteractable())
        {
            return;
        }
        onConfirmed?.Invoke(this);
    }
}
