using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MathCardGameController : MonoBehaviour
{
    [Header("Inputs")]
    [SerializeField] private TMP_InputField targetInput;
    [SerializeField] private TMP_InputField formulaInput;

    [Header("Labels")]
    [SerializeField] private TextMeshProUGUI[] cardLabels = new TextMeshProUGUI[4];
    [SerializeField] private TextMeshProUGUI targetLabel;
    [SerializeField] private TextMeshProUGUI timerLabel;
    [SerializeField] private TextMeshProUGUI statusLabel;
    [SerializeField] private TextMeshProUGUI historyLabel;

    [Header("Buttons")]
    [SerializeField] private Button[] cardButtons = new Button[4];
    [SerializeField] private Button[] formulaButtons = new Button[0];

    [Header("Rules")]
    [SerializeField] private int minTarget = 1;
    [SerializeField] private int maxTarget = 50;
    [SerializeField] private int cardsRevealedBeforeTarget = 2;
    [SerializeField] private float roundDuration = 15f;

    private const int MaxSubmitHistory = 3;

    private readonly List<RemiCard> currentCards = new List<RemiCard>(4);
    private readonly List<FormulaEntry> formulaEntries = new List<FormulaEntry>();
    private readonly List<string> submitHistory = new List<string>(MaxSubmitHistory);
    private int currentTarget;
    private float timeLeft;
    private bool hasTarget;
    private bool cardsRevealed;
    private bool timerRunning;
    private bool isRoundOver;

    private void Start()
    {
        StartNewRound();
    }

    private void Update()
    {
        if (!timerRunning)
        {
            return;
        }

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            timerRunning = false;
            isRoundOver = true;

            if (formulaInput != null)
            {
                formulaInput.interactable = false;
            }

            RefreshButtonStates();
            SetStatus("TIME'S UP! You ran out of time.");
        }

        RefreshTimerView();
    }

    public void StartNewRound()
    {
        currentCards.Clear();
        currentCards.AddRange(RemiDeck.DrawCards(4));
        formulaEntries.Clear();
        submitHistory.Clear();

        currentTarget = 0;
        timeLeft = roundDuration;
        hasTarget = false;
        cardsRevealed = false;
        timerRunning = false;
        isRoundOver = false;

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
        RefreshTimerView();
        RefreshFormulaView();
        RefreshHistoryView();
        RefreshButtonStates();
    }

    public void ConfirmTarget()
    {
        if (isRoundOver)
        {
            SetStatus("Round is over. Start a new round to try again.");
            return;
        }

        if (hasTarget)
        {
            SetStatus("Target already confirmed.");
            return;
        }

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
        timeLeft = roundDuration;
        hasTarget = true;
        cardsRevealed = true;
        timerRunning = true;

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
        RefreshTimerView();
        RefreshButtonStates();
    }

    public void SubmitFormula()
    {
        if (isRoundOver)
        {
            SetStatus("Round is over. Start a new round to try again.");
            return;
        }

        if (!hasTarget)
        {
            SetStatus("Choose the target first.");
            return;
        }

        if (!timerRunning)
        {
            SetStatus("TIME'S UP! Start a new round to try again.");
            return;
        }

        string formula = formulaInput != null ? formulaInput.text : string.Empty;
        FormulaCheckResult result = RemiFormulaChecker.Check(formula, currentCards, currentTarget);

        if (result.IsWin)
        {
            timerRunning = false;
            isRoundOver = true;
            if (formulaInput != null)
            {
                formulaInput.interactable = false;
            }

            RefreshButtonStates();
            SetStatus($"WIN! {formula} = {result.Value:0.###}");
            return;
        }

        if (result.IsValidFormula)
        {
            AddSubmitHistory(formula, result.Value);
            SetStatus($"Result is {result.Value:0.###}, target is {currentTarget}. Try again.");
            return;
        }

        SetStatus($"Invalid formula: {result.Message}");
    }

    public void AddCardToFormula(int cardIndex)
    {
        if (!CanEditFormula())
        {
            return;
        }

        if (cardIndex < 0 || cardIndex >= currentCards.Count)
        {
            SetStatus("Card index is out of range.");
            return;
        }

        if (IsCardUsed(cardIndex))
        {
            SetStatus("That card is already used.");
            return;
        }

        formulaEntries.Add(FormulaEntry.Card(currentCards[cardIndex].Value.ToString(), cardIndex));
        RefreshFormulaView();
        RefreshButtonStates();
    }

    public void AddAddOperator()
    {
        AddFormulaText("+");
    }

    public void AddSubtractOperator()
    {
        AddFormulaText("-");
    }

    public void AddMultiplyOperator()
    {
        AddFormulaText("*");
    }

    public void AddDivideOperator()
    {
        AddFormulaText("/");
    }

    public void AddPowerOperator()
    {
        AddFormulaText("^");
    }

    public void AddRootOperator()
    {
        AddFormulaText("sqrt(");
    }

    public void AddLogOperator()
    {
        AddFormulaText("log(");
    }

    public void AddLeftBracket()
    {
        AddFormulaText("(");
    }

    public void AddRightBracket()
    {
        AddFormulaText(")");
    }

    public void UndoFormula()
    {
        if (!CanEditFormula())
        {
            return;
        }

        if (formulaEntries.Count == 0)
        {
            return;
        }

        formulaEntries.RemoveAt(formulaEntries.Count - 1);
        RefreshFormulaView();
        RefreshButtonStates();
    }

    public void ClearFormula()
    {
        if (!CanEditFormula())
        {
            return;
        }

        formulaEntries.Clear();
        RefreshFormulaView();
        RefreshButtonStates();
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

    private void AddFormulaText(string text)
    {
        if (!CanEditFormula())
        {
            return;
        }

        formulaEntries.Add(FormulaEntry.Symbol(text));
        RefreshFormulaView();
    }

    private bool CanEditFormula()
    {
        if (isRoundOver)
        {
            SetStatus("Round is over. Start a new round to try again.");
            return false;
        }

        if (!hasTarget)
        {
            SetStatus("Choose the target first.");
            return false;
        }

        if (!timerRunning)
        {
            SetStatus("TIME'S UP! Start a new round to try again.");
            return false;
        }

        return true;
    }

    private bool IsCardUsed(int cardIndex)
    {
        foreach (FormulaEntry entry in formulaEntries)
        {
            if (entry.CardIndex == cardIndex)
            {
                return true;
            }
        }

        return false;
    }

    private void RefreshFormulaView()
    {
        if (formulaInput == null)
        {
            return;
        }

        formulaInput.text = string.Concat(formulaEntries);
    }

    private void AddSubmitHistory(string formula, double result)
    {
        string entry = $"{formula} = {result:0.###}";
        submitHistory.Remove(entry);
        submitHistory.Insert(0, entry);

        if (submitHistory.Count > MaxSubmitHistory)
        {
            submitHistory.RemoveAt(submitHistory.Count - 1);
        }

        RefreshHistoryView();
    }

    private void RefreshHistoryView()
    {
        if (historyLabel != null)
        {
            historyLabel.text = string.Join("\n", submitHistory);
        }
    }

    private void RefreshTimerView()
    {
        if (timerLabel != null)
        {
            timerLabel.text = Mathf.CeilToInt(timeLeft).ToString();
        }
    }

    private void RefreshButtonStates()
    {
        bool canEditFormula = hasTarget && timerRunning && !isRoundOver;

        for (int i = 0; i < cardButtons.Length; i++)
        {
            if (cardButtons[i] == null)
            {
                continue;
            }

            bool hasCard = i < currentCards.Count;
            cardButtons[i].interactable = canEditFormula && hasCard && !IsCardUsed(i);
        }

        foreach (Button button in formulaButtons)
        {
            if (button != null)
            {
                button.interactable = canEditFormula;
            }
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

    private readonly struct FormulaEntry
    {
        private FormulaEntry(string text, int cardIndex)
        {
            Text = text;
            CardIndex = cardIndex;
        }

        public string Text { get; }
        public int CardIndex { get; }

        public static FormulaEntry Symbol(string text)
        {
            return new FormulaEntry(text, -1);
        }

        public static FormulaEntry Card(string text, int cardIndex)
        {
            return new FormulaEntry(text, cardIndex);
        }

        public override string ToString()
        {
            return Text;
        }
    }
}
