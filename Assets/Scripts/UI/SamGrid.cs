using System;
using UnholyTrinity.Helpers;
using UnholyTrinity.Hex;
using UnholyTrinity.Players;
using UnholyTrinity.Turns;
using UnityEngine;
using UnityEngine.UI;

public class SamGrid : MonoBehaviour
{
    [SerializeField] private SamGridCell cellPrefab;
    [SerializeField] private Sprite holdFireIcon;

    [SerializeField] private Transform cells;
    [SerializeField] private Image seal;

    [SerializeField] [Range(0f, 1f)] private float openSealAlpha = 0.2f;

    private static readonly SAMType[] SamSteps = (SAMType[])Enum.GetValues(typeof(SAMType));

    public void Show(Player current, Action<int, SAMType> onCellClicked)
    {
        Clear();
        cells.gameObject.SetActive(true);
        SetSealAlpha(openSealAlpha);

        for (int tickIndex = 0; tickIndex < TurnManager.TicksPerTurn; tickIndex++)
        {
            int cellTickIndex = tickIndex;
            bool isPlanningTick = tickIndex == current.PlanningTickOfTurn - 1;

            foreach (SAMType step in SamSteps)
            {
                bool confirmed = current.IsStepConfirmed(tickIndex, step);
                SamGridCell cell = Instantiate(cellPrefab, cells);

                cell.Setup(
                    () => onCellClicked(cellTickIndex, step),
                    confirmed,
                    isPlanningTick && step == current.PlanningStep
                );

                if (confirmed)
                {
                    ShowPlannedStep(cell, current.GetPlannedAction(tickIndex), step);
                }
            }
        }
    }

    public void Seal()
    {
        Clear();
        cells.gameObject.SetActive(false);
        SetSealAlpha(1f);
    }

    private void SetSealAlpha(float alpha)
    {
        Color color = seal.color;
        color.a = alpha;
        seal.color = color;
    }

    private void ShowPlannedStep(SamGridCell cell, UnholyAction action, SAMType step)
    {
        switch (step)
        {
            case SAMType.Shoot:
                cell.ShowIcon(action.PlannedShot != null
                    ? action.PlannedShot.Data.Icon
                    : holdFireIcon);
                break;
            case SAMType.Aim:
                cell.ShowAim(action.PlannedAim);
                break;
            case SAMType.Move:
                cell.ShowText(action.PlannedDirection.HasValue
                    ? action.PlannedDirection.Value.DisplayName(HexOrientation.PointyTop)
                    : "Brake");
                break;
        }
    }

    private void Clear()
    {
        foreach (Transform child in cells)
        {
            Destroy(child.gameObject);
        }
    }
}