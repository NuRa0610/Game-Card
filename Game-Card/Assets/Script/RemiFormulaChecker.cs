using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public readonly struct FormulaCheckResult
{
    private FormulaCheckResult(bool isValidFormula, bool isWin, double value, string message)
    {
        IsValidFormula = isValidFormula;
        IsWin = isWin;
        Value = value;
        Message = message;
    }

    public bool IsValidFormula { get; }
    public bool IsWin { get; }
    public double Value { get; }
    public string Message { get; }

    public static FormulaCheckResult Invalid(string message)
    {
        return new FormulaCheckResult(false, false, 0d, message);
    }

    public static FormulaCheckResult Valid(double value, int target)
    {
        bool isWin = Math.Abs(value - target) < 0.0001d;
        return new FormulaCheckResult(true, isWin, value, isWin ? "Correct." : "Wrong result.");
    }
}

public static class RemiFormulaChecker
{
    public static FormulaCheckResult Check(string formula, IReadOnlyList<RemiCard> cards, int target)
    {
        if (string.IsNullOrWhiteSpace(formula))
        {
            return FormulaCheckResult.Invalid("Formula is empty.");
        }

        if (!TryTokenize(formula, out List<Token> tokens, out string tokenizeError))
        {
            return FormulaCheckResult.Invalid(tokenizeError);
        }

        if (!UsesEveryCardOnce(tokens, cards, out string cardError))
        {
            return FormulaCheckResult.Invalid(cardError);
        }

        Parser parser = new Parser(tokens);
        if (!parser.TryParse(out double value, out string parseError))
        {
            return FormulaCheckResult.Invalid(parseError);
        }

        return FormulaCheckResult.Valid(value, target);
    }

    private static bool TryTokenize(string formula, out List<Token> tokens, out string error)
    {
        tokens = new List<Token>();
        error = string.Empty;

        for (int i = 0; i < formula.Length; i++)
        {
            char character = formula[i];

            if (char.IsWhiteSpace(character))
            {
                continue;
            }

            if (char.IsDigit(character))
            {
                int start = i;
                while (i + 1 < formula.Length && char.IsDigit(formula[i + 1]))
                {
                    i++;
                }

                string numberText = formula.Substring(start, i - start + 1);
                if (!int.TryParse(numberText, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
                {
                    error = $"Could not read number '{numberText}'.";
                    return false;
                }

                tokens.Add(Token.FromNumber(value));
                continue;
            }

            if (char.IsLetter(character))
            {
                int start = i;
                while (i + 1 < formula.Length && char.IsLetterOrDigit(formula[i + 1]))
                {
                    i++;
                }

                string word = formula.Substring(start, i - start + 1).ToLowerInvariant();
                switch (word)
                {
                    case "x":
                        tokens.Add(Token.Operator(TokenType.Multiply));
                        break;
                    case "sqrt":
                    case "root":
                        tokens.Add(Token.Operator(TokenType.SquareRoot));
                        break;
                    case "log":
                    case "log10":
                        tokens.Add(Token.Operator(TokenType.Log));
                        break;
                    default:
                        error = $"'{word}' is not allowed. Use numbers, +, -, *, /, :, x, ^, sqrt(...), log(...), and brackets.";
                        return false;
                }

                continue;
            }

            switch (character)
            {
                case '+':
                    tokens.Add(Token.Operator(TokenType.Plus));
                    break;
                case '-':
                    tokens.Add(Token.Operator(TokenType.Minus));
                    break;
                case '*':
                case 'x':
                case 'X':
                    tokens.Add(Token.Operator(TokenType.Multiply));
                    break;
                case '/':
                case ':':
                    tokens.Add(Token.Operator(TokenType.Divide));
                    break;
                case '^':
                    tokens.Add(Token.Operator(TokenType.Power));
                    break;
                case '(':
                    tokens.Add(Token.Operator(TokenType.LeftParenthesis));
                    break;
                case ')':
                    tokens.Add(Token.Operator(TokenType.RightParenthesis));
                    break;
                default:
                    error = $"'{character}' is not allowed. Use numbers, +, -, *, /, :, x, ^, sqrt(...), log(...), and brackets.";
                    return false;
            }
        }

        return true;
    }

    private static bool UsesEveryCardOnce(IReadOnlyList<Token> tokens, IReadOnlyList<RemiCard> cards, out string error)
    {
        Dictionary<int, int> available = CountValues(cards.Select(card => card.Value));
        Dictionary<int, int> used = CountValues(tokens.Where(token => token.Type == TokenType.Number).Select(token => token.Number));

        int usedCardCount = used.Values.Sum();
        if (usedCardCount != cards.Count)
        {
            error = $"Use exactly {cards.Count} cards. You used {usedCardCount}.";
            return false;
        }

        foreach (KeyValuePair<int, int> pair in available)
        {
            used.TryGetValue(pair.Key, out int usedCount);
            if (usedCount != pair.Value)
            {
                error = $"Use value {pair.Key} exactly {pair.Value} time(s).";
                return false;
            }
        }

        foreach (KeyValuePair<int, int> pair in used)
        {
            if (!available.ContainsKey(pair.Key))
            {
                error = $"Value {pair.Key} is not one of your cards.";
                return false;
            }
        }

        error = string.Empty;
        return true;
    }

    private static Dictionary<int, int> CountValues(IEnumerable<int> values)
    {
        Dictionary<int, int> counts = new Dictionary<int, int>();

        foreach (int value in values)
        {
            counts.TryGetValue(value, out int count);
            counts[value] = count + 1;
        }

        return counts;
    }

    private enum TokenType
    {
        Number,
        Plus,
        Minus,
        Multiply,
        Divide,
        Power,
        SquareRoot,
        Log,
        LeftParenthesis,
        RightParenthesis,
    }

    private readonly struct Token
    {
        private Token(TokenType type, int number)
        {
            Type = type;
            Number = number;
        }

        public TokenType Type { get; }
        public int Number { get; }

        public static Token FromNumber(int number)
        {
            return new Token(TokenType.Number, number);
        }

        public static Token Operator(TokenType type)
        {
            return new Token(type, 0);
        }
    }

    private sealed class Parser
    {
        private readonly IReadOnlyList<Token> tokens;
        private int index;

        public Parser(IReadOnlyList<Token> tokens)
        {
            this.tokens = tokens;
        }

        public bool TryParse(out double value, out string error)
        {
            if (!TryParseExpression(out value, out error))
            {
                return false;
            }

            if (index < tokens.Count)
            {
                error = "Unexpected symbol after the formula ended.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        private bool TryParseExpression(out double value, out string error)
        {
            if (!TryParseTerm(out value, out error))
            {
                return false;
            }

            while (Match(TokenType.Plus) || Match(TokenType.Minus))
            {
                TokenType operatorType = Previous().Type;
                if (!TryParseTerm(out double right, out error))
                {
                    return false;
                }

                value = operatorType == TokenType.Plus ? value + right : value - right;
            }

            error = string.Empty;
            return true;
        }

        private bool TryParseTerm(out double value, out string error)
        {
            if (!TryParsePower(out value, out error))
            {
                return false;
            }

            while (Match(TokenType.Multiply) || Match(TokenType.Divide))
            {
                TokenType operatorType = Previous().Type;
                if (!TryParsePower(out double right, out error))
                {
                    return false;
                }

                if (operatorType == TokenType.Divide)
                {
                    if (Math.Abs(right) < 0.0001d)
                    {
                        error = "Cannot divide by zero.";
                        return false;
                    }

                    value /= right;
                    continue;
                }

                value *= right;
            }

            error = string.Empty;
            return true;
        }

        private bool TryParsePower(out double value, out string error)
        {
            if (!TryParseFactor(out value, out error))
            {
                return false;
            }

            if (Match(TokenType.Power))
            {
                if (!TryParsePower(out double exponent, out error))
                {
                    return false;
                }

                value = Math.Pow(value, exponent);
            }

            error = string.Empty;
            return true;
        }

        private bool TryParseFactor(out double value, out string error)
        {
            if (Match(TokenType.Plus))
            {
                return TryParseFactor(out value, out error);
            }

            if (Match(TokenType.Minus))
            {
                if (!TryParseFactor(out value, out error))
                {
                    return false;
                }

                value = -value;
                return true;
            }

            if (Match(TokenType.SquareRoot))
            {
                if (!TryParseFunctionArgument(out double argument, out error))
                {
                    value = 0d;
                    return false;
                }

                if (argument < 0d)
                {
                    value = 0d;
                    error = "Cannot take square root of a negative value.";
                    return false;
                }

                double root = Math.Sqrt(argument);
                double roundedRoot = Math.Round(root);
                if (Math.Abs(root - roundedRoot) > 0.0001d)
                {
                    value = 0d;
                    error = "Square root must have a whole-number result.";
                    return false;
                }

                value = roundedRoot;
                error = string.Empty;
                return true;
            }

            if (Match(TokenType.Log))
            {
                if (!TryParseFunctionArgument(out double argument, out error))
                {
                    value = 0d;
                    return false;
                }

                if (Math.Abs(argument - 10d) > 0.0001d)
                {
                    value = 0d;
                    error = "Log can only be used with value 10.";
                    return false;
                }

                value = 1d;
                error = string.Empty;
                return true;
            }

            if (Match(TokenType.Number))
            {
                value = Previous().Number;
                error = string.Empty;
                return true;
            }

            if (Match(TokenType.LeftParenthesis))
            {
                if (!TryParseExpression(out value, out error))
                {
                    return false;
                }

                if (!Match(TokenType.RightParenthesis))
                {
                    error = "Missing closing bracket.";
                    return false;
                }

                error = string.Empty;
                return true;
            }

            value = 0d;
            error = "Expected a card number, function, or opening bracket.";
            return false;
        }

        private bool TryParseFunctionArgument(out double value, out string error)
        {
            if (!Match(TokenType.LeftParenthesis))
            {
                value = 0d;
                error = "Function needs an opening bracket.";
                return false;
            }

            if (!TryParseExpression(out value, out error))
            {
                return false;
            }

            if (!Match(TokenType.RightParenthesis))
            {
                error = "Missing closing bracket.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        private bool Match(TokenType type)
        {
            if (index >= tokens.Count || tokens[index].Type != type)
            {
                return false;
            }

            index++;
            return true;
        }

        private Token Previous()
        {
            return tokens[index - 1];
        }
    }
}
