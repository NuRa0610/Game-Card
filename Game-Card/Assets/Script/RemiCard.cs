using System.Collections.Generic;
using UnityEngine;

public readonly struct RemiCard
{
    public RemiCard(string displayText, int value)
    {
        DisplayText = displayText;
        Value = value;
    }

    public string DisplayText { get; }
    public int Value { get; }
}

public static class RemiDeck
{
    private static readonly RemiCard[] CardPool =
    {
        new RemiCard("A", 1),
        new RemiCard("2", 2),
        new RemiCard("3", 3),
        new RemiCard("4", 4),
        new RemiCard("5", 5),
        new RemiCard("6", 6),
        new RemiCard("7", 7),
        new RemiCard("8", 8),
        new RemiCard("9", 9),
        new RemiCard("10", 10),
        new RemiCard("J", 10),
        new RemiCard("Q", 10),
        new RemiCard("K", 10),
    };

    public static List<RemiCard> DrawCards(int count)
    {
        List<RemiCard> cards = new List<RemiCard>(count);

        for (int i = 0; i < count; i++)
        {
            cards.Add(CardPool[Random.Range(0, CardPool.Length)]);
        }

        return cards;
    }
}
