using System.Collections.Generic;

namespace OpenGame.GameModules.ShengJi;

public enum ShengJiSuit { None = 0, Spade = 1, Heart = 2, Club = 3, Diamond = 4 }

/// <summary>
/// Rank 2-14 (Ace=14).  15=SmallJoker, 16=BigJoker.
/// Copy 0/1 distinguishes the two physically identical cards in the double deck.
/// </summary>
public readonly record struct ShengJiCard(int Rank, ShengJiSuit Suit, int Copy)
{
    public bool IsJoker      => Rank >= 15;
    public bool IsBigJoker   => Rank == 16;
    public bool IsSmallJoker => Rank == 15;

    /// Points contributed when captured: 5=5 pts, 10=10 pts, K(13)=10 pts.
    public int PointValue => Rank switch { 5 => 5, 10 => 10, 13 => 10, _ => 0 };

    /// Build the full 108-card double deck.
    public static List<ShengJiCard> BuildDoubleDeck()
    {
        var cards = new List<ShengJiCard>(108);
        for (int copy = 0; copy < 2; copy++)
        {
            for (int rank = 2; rank <= 14; rank++)
                foreach (var s in new[] { ShengJiSuit.Spade, ShengJiSuit.Heart,
                                          ShengJiSuit.Club,  ShengJiSuit.Diamond })
                    cards.Add(new ShengJiCard(rank, s, copy));
            cards.Add(new ShengJiCard(15, ShengJiSuit.None, copy)); // Small Joker
            cards.Add(new ShengJiCard(16, ShengJiSuit.None, copy)); // Big Joker
        }
        return cards; // 108 cards
    }
}
