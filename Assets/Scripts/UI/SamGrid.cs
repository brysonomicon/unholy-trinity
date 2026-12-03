using System;
using System.Collections;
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

    [SerializeField] [Min(0.01f)] private float burnDuration = 1.2f;

    private static readonly SAMType[] SamSteps = (SAMType[])Enum.GetValues(typeof(SAMType));
    private static readonly int BurnId = Shader.PropertyToID("_Burn");

    private Material _sealMaterial;
    private Coroutine _burnRoutine;

    private bool _isOpen;

    private void Awake()
    {
        _sealMaterial = new Material(seal.material);
        seal.material = _sealMaterial;
    }

    private void OnDestroy()
    {
        Destroy(_sealMaterial);
    }

    public void Show(Player current, Action<int, SAMType> onCellClicked)
    {
        Clear();
        cells.gameObject.SetActive(true);
        _isOpen = true;
        SetBurn(0f);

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

        if (_isOpen)
        {
            _isOpen = false;
            _burnRoutine = StartCoroutine(BurnIn());
        }
    }

    public void Unseal()
    {
        SetBurn(0f);
    }

    private void SetBurn(float burn)
    {
        if (_burnRoutine != null)
        {
            StopCoroutine(_burnRoutine);
            _burnRoutine = null;
        }

        _sealMaterial.SetFloat(BurnId, burn);
    }

    private IEnumerator BurnIn()
    {
        for (float elapsed = 0f; elapsed < burnDuration; elapsed += Time.deltaTime)
        {
            _sealMaterial.SetFloat(BurnId, elapsed / burnDuration);
            yield return null;
        }

        _sealMaterial.SetFloat(BurnId, 1f);
        _burnRoutine = null;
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