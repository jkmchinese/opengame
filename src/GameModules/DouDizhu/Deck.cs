using System;
using System.Collections.Generic;

namespace OpenGame.GameModules.DouDizhu;

public static class Deck
{
    /// <summary>
    /// Shuffle and deal 3 hands of 17 cards plus 3 hole cards.
    /// Returns (hand0, hand1, hand2, holeCards).
    /// </summary>
    public static (List<Card> h0, List<Card> h1, List<Card> h2, List<Card> hole)
        ShuffleAndDeal(int seed)
    {
        var cards = Card.BuildDeck();
        var rng = new Random(seed);
        // Fisher-Yates shuffle
        for (int i = cards.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }
        return (
            cards.GetRange(0,  17),
            cards.GetRange(17, 17),
            cards.GetRange(34, 17),
            cards.GetRange(51, 3)
        );
    }
}
