using System;
using TMPro;
using UnholyTrinity.Audio;
using UnholyTrinity.Helpers;
using UnholyTrinity.Players;
using UnholyTrinity.Hex;
using UnholyTrinity.Managers;
using UnholyTrinity.Replays;
using UnholyTrinity.Turns;
using UnholyTrinity.Weapons;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [SerializeField] private GameObject cardSection;
    [SerializeField] private LaneCard laneCardPrefab;
    [SerializeField] private SamGrid playerOneSamGrid;
    [SerializeField] private SamGrid playerTwoSamGrid;

    [SerializeField] private Vector2 deckOffset = new Vector2(25f, 25f);

    [SerializeField] private GameObject deckControls;
    [SerializeField] private Button backButton;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button endTurnButton;

    private static readonly SAMType[] SamSteps = (SAMType[])Enum.GetValues(typeof(SAMType));

    private void Awake()
    {
        TurnManager.NewPhaseEvent += OnNewPhase;
        ReplayManager.ReplayModeChanged += OnReplayModeChanged;

        backButton.onClick.AddListener(OnBackClicked);
        confirmButton.onClick.AddListener(OnConfirmClicked);
        endTurnButton.onClick.AddListener(TurnManager.EndTurn);
    }

    private void OnDestroy()
    {
        TurnManager.NewPhaseEvent -= OnNewPhase;
        ReplayManager.ReplayModeChanged -= OnReplayModeChanged;
    }

    private void OnNewPhase(TurnPhase newPhase)
    {
        ClearCardSection();

        playerOneSamGrid.Seal();
        playerTwoSamGrid.Seal();

        if (newPhase == TurnPhase.PlayerOne)
        {
            playerOneSamGrid.Unseal();
            playerTwoSamGrid.Unseal();
        }

        if (newPhase == TurnPhase.Resolution || ReplayManager.IsReplaying)
        {
            deckControls.SetActive(false);
            return;
        }

        GenerateActionCards(GameManager.Instance.CurrentPlayer);
    }

    private void OnReplayModeChanged(bool replaying)
    {
        OnNewPhase(TurnManager.CurrentPhase);
    }

    private SamGrid GetSamGrid(Player player)
    {
        return player.turnPhase == TurnPhase.PlayerOne
            ? playerOneSamGrid
            : playerTwoSamGrid;
    }

    private void OnBackClicked()
    {
        var current = GameManager.Instance.CurrentPlayer;
        if (current == null)
        {
            throw new ArgumentException("Back button was clicked when it wasn't a players turn!");
        }

        current.StepBackPlanning();
        RefreshCards();
    }

    private void OnConfirmClicked()
    {
        var current = GameManager.Instance.CurrentPlayer;
        if (current == null)
        {
            throw new ArgumentException("Next button was clicked when it wasn't a players turn!");
        }

        if (!current.CanAdvancePlanningStep)
        {
            return;
        }

        current.AdvancePlanningStep();
        RefreshCards();
    }

    private void GenerateActionCards(Player current)
    {
        // only the steps not yet confirmed this tick are in the deck
        for (int stepIndex = SamSteps.Length - 1; stepIndex >= (int)current.PlanningStep; stepIndex--)
        {
            LaneCard card = SamSteps[stepIndex] switch
            {
                SAMType.Shoot => CreateShootCard(),
                SAMType.Aim   => CreateAimCard(),
                _             => CreateMoveCard(),
            };

            int depthInDeck = stepIndex - (int)current.PlanningStep;
            ((RectTransform)card.transform).anchoredPosition = deckOffset * depthInDeck;
        }

        GetSamGrid(current).Show(current, (tickIndex, step) => PlanAndRefresh(() =>
        {
            if (current.IsStepConfirmed(tickIndex, step))
            {
                current.RewindPlanningTo(tickIndex, step);
            }
            else
            {
                current.AdvancePlanningTo(tickIndex, step);
            }
        }));

        deckControls.SetActive(true);
        backButton.interactable =
            current.PlanningTickOfTurn > 1 || current.PlanningStep != SAMType.Shoot;
        confirmButton.interactable = current.CanAdvancePlanningStep;

        return;

        LaneCard CreateShootCard()
        {
            Weapon weapon = current.CurrentWeapon;
            float fireReadiness = current.PlannedFireReadiness;
            LaneCard shootCard = CreateLaneCard("Shoot")
                .SetFill(fireReadiness < 1f ? fireReadiness : 0f);

            foreach (Weapon heldWeapon in current.Weapons)
            {
                shootCard.AddOption("",
                    () => PlanAndRefresh(() =>
                    {
                        if (current.CurrentWeapon != heldWeapon)
                        {
                            AudioManager.PlayOneShot(FmodEvents.Instance.WeaponSwitch, transform.position);
                        }

                        current.SelectWeapon(heldWeapon);
                    }),
                    icon: heldWeapon.Data.Icon,
                    selected: heldWeapon == current.CurrentWeapon);
            }

            return shootCard
                .AddRow()
                .AddOption($"{current.GetUnplannedAmmo(weapon)}/{weapon.Data.MaxAmmo}",
                    () => PlanAndRefresh(() => current.PlanShot(weapon)),
                    current.CanPlanShot(weapon),
                    selected: current.IsPlanningShot(weapon))
                .AddRow()
                .AddOption("Hold", () => PlanAndRefresh(current.PlanHoldFire),
                    current.PlanningStep == SAMType.Shoot,
                    selected: current.IsHoldingFire);
        }

        LaneCard CreateAimCard()
        {
            return CreateLaneCard("Aim")
                .AddOption("CCW", () => PlanAndRefresh(() => current.PlanRotation(false)),
                    current.CanPlanRotation(false),
                    selected: current.IsPlanningRotation(false))
                .AddOption("CW", () => PlanAndRefresh(() => current.PlanRotation(true)),
                    current.CanPlanRotation(true),
                    selected: current.IsPlanningRotation(true))
                .AddRow()
                .AddOption("Hold", () => PlanAndRefresh(current.PlanHoldAim),
                    current.PlanningStep == SAMType.Aim,
                    selected: current.IsHoldingAim);
        }

        LaneCard CreateMoveCard()
        {
            LaneCard moveCard = CreateLaneCard("Move");
            AddMoveOption(moveCard, "NW", HexDirection.D2);
            AddMoveOption(moveCard, "NE", HexDirection.D1);
            moveCard.AddRow();
            AddMoveOption(moveCard, "W", HexDirection.D3);
            AddMoveOption(moveCard, "Brake", null);
            AddMoveOption(moveCard, "E", HexDirection.D0);
            moveCard.AddRow();
            AddMoveOption(moveCard, "SW", HexDirection.D4);
            AddMoveOption(moveCard, "SE", HexDirection.D5);
            return moveCard;
        }

        // does a planning action and then rebuilds every card so they reflect new plan
        void PlanAndRefresh(Action planAction)
        {
            planAction();
            ClearCardSection();
            GenerateActionCards(current);
        }

        void AddMoveOption(LaneCard card, string label, HexDirection? direction)
        {
            card.AddOption(
                label,
                () => PlanAndRefresh(() => current.PlanMove(direction)),
                current.PlanningStep == SAMType.Move,
                selected: current.IsPlanningMove(direction));
        }
    }

    // make the tile clicks rebuild cards
    public void RefreshCards()
    {
        ClearCardSection();
        GenerateActionCards(GameManager.Instance.CurrentPlayer);
    }

    private LaneCard CreateLaneCard(string title)
    {
        return Instantiate(laneCardPrefab, cardSection.transform).Setup(title);
    }

    private void ClearCardSection()
    {
        //? [CB] I wonder if it'd be worth caching and enabling/disabling cards
        foreach (Transform child in cardSection.transform)
        {
            Destroy(child.gameObject);
        }
    }
}