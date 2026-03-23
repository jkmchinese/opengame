using System;
using System.Collections.Generic;

namespace OpenGame.GameModules.ShengJi;

public static class ShengJiDeck
{
    /// <summary>
    /// Shuffle and deal 108 cards: 25 per player (4 players) + 8 kitty (底牌).
    /// Returns (hands[4], kitty).
    /// </summary>
    public static (List<ShengJiCard>[] hands, List<ShengJiCard> kitty) ShuffleAndDeal(int seed)
    {
        var cards = ShengJiCard.BuildDoubleDeck(); // 108 cards
        var rng   = new Random(seed);
        // Fisher-Yates shuffle
        for (int i = cards.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }
        // 4 × 25 = 100; remaining 8 = kitty
        var hands = new List<ShengJiCard>[4];
        for (int p = 0; p < 4; p++)
            hands[p] = new List<ShengJiCard>(cards.GetRange(p * 25, 25));
        var kitty = new List<ShengJiCard>(cards.GetRange(100, 8));
        return (hands, kitty);
    }
}
