using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class NewMonoBehaviourScript : MonoBehaviour
{
    [Header("Inputs")]
    [SerializeField] private TMP_InputField targetInput;
    [SerializeField] private TMP_InputField formulaInput;

    [Header("Labels")]
    [SerializeField] private TextMeshProUGUI[] cardLabels = new TextMeshProUGUI[4];
    [SerializeField] private TextMeshProUGUI targetLabel;
    [SerializeField] private TextMeshProUGUI statusLabel;

    [Header("Rules")]
    [SerializeField] private int minTarget = 1;
    [SerializeField] private int maxTarget = 50;
    [SerializeField] private int cardsRevealedBeforeTarget = 2;

    private readonly List<RemiCard> currentCards = new List<RemiCard>(4);
    private int currentTarget;
    private bool hasTarget;
    private bool cardsRevealed;

    private void Start()
    {
        StartNewRound();
    }

    public void StartNewRound()
    {
        currentCards.Clear();
        currentCards.AddRange(RemiDeck.DrawCards(4));

        currentTarget = 0;
        hasTarget = false;
        cardsRevealed = false;

        if (targetInput != null)
        {
            targetInput.text = string.Empty;
            targetInput.interactable = true;
        }

        if (formulaInput != null)
        {
            formulaInput.text = string.Empty;
            formulaInput.interactable = false;
        }

        SetStatus($"Choose a target number from {minTarget} to {maxTarget}.");
        RefreshView();
    }

    public void ConfirmTarget()
    {
        if (targetInput == null || !int.TryParse(targetInput.text, out int target))
        {
            SetStatus("Target must be a whole number.");
            return;
        }

        if (target < minTarget || target > maxTarget)
        {
            SetStatus($"Target must be between {minTarget} and {maxTarget}.");
            return;
        }

        currentTarget = target;
        hasTarget = true;
        cardsRevealed = true;

        if (targetInput != null)
        {
            targetInput.interactable = false;
        }

        if (formulaInput != null)
        {
            formulaInput.interactable = true;
            formulaInput.ActivateInputField();
        }

        SetStatus("All cards revealed. Use every card exactly once.");
        RefreshView();
    }

    public void SubmitFormula()
    {
        if (!hasTarget)
        {
            SetStatus("Choose the target first.");
            return;
        }

        string formula = formulaInput != null ? formulaInput.text : string.Empty;
        FormulaCheckResult result = RemiFormulaChecker.Check(formula, currentCards, currentTarget);

        if (result.IsWin)
        {
            SetStatus($"WIN! {formula} = {result.Value:0.###}");
            return;
        }

        if (result.IsValidFormula)
        {
            SetStatus($"LOSE. Result is {result.Value:0.###}, target is {currentTarget}.");
            return;
        }

        SetStatus($"Invalid formula: {result.Message}");
    }

    private void RefreshView()
    {
        for (int i = 0; i < cardLabels.Length; i++)
        {
            if (cardLabels[i] == null)
            {
                continue;
            }

            if (i >= currentCards.Count)
            {
                cardLabels[i].text = string.Empty;
                continue;
            }

            bool showCard = cardsRevealed || i < cardsRevealedBeforeTarget;
            cardLabels[i].text = showCard ? currentCards[i].DisplayText : "?";
        }

        if (targetLabel != null)
        {
            targetLabel.text = hasTarget ? currentTarget.ToString() : "-";
        }
    }

    private void SetStatus(string message)
    {
        if (statusLabel != null)
        {
            statusLabel.text = message;
        }

        Debug.Log(message);
    }
}
