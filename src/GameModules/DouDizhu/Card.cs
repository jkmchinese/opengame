using System;
using System.Collections.Generic;

namespace OpenGame.GameModules.DouDizhu;

public enum Suit { Spade = 0, Heart = 1, Diamond = 2, Club = 3, JokerSmall = 4, JokerBig = 5 }

/// <summary>
/// Rank: 3=3, 4=4, ... 10=10, J=11, Q=12, K=13, A=14, 2=15, SmallJoker=16, BigJoker=17
/// </summary>
public sealed class Card : IEquatable<Card>
{
    public int Rank { get; }
    public Suit Suit { get; }

    public Card(int rank, Suit suit) { Rank = rank; Suit = suit; }

    public static Card SmallJoker => new(16, Suit.JokerSmall);
    public static Card BigJoker   => new(17, Suit.JokerBig);

    public bool IsJoker => Suit is Suit.JokerSmall or Suit.JokerBig;

    public bool Equals(Card? other) => other is not null && Rank == other.Rank && Suit == other.Suit;
    public override bool Equals(object? obj) => obj is Card c && Equals(c);
    public override int GetHashCode() => HashCode.Combine(Rank, Suit);
    public override string ToString() => IsJoker ? (Rank == 16 ? "SmJ" : "BgJ") : $"{RankName}{SuitChar}";

    private string RankName => Rank switch
    {
        11 => "J", 12 => "Q", 13 => "K", 14 => "A", 15 => "2",
        _ => Rank.ToString()
    };
    private char SuitChar => Suit switch
    {
        Suit.Spade => '♠', Suit.Heart => '♥', Suit.Diamond => '♦', Suit.Club => '♣', _ => ' '
    };

    /// <summary>Build the full 54-card deck ordered by rank ascending.</summary>
    public static List<Card> BuildDeck()
    {
        var deck = new List<Card>(54);
        foreach (Suit s in new[] { Suit.Spade, Suit.Heart, Suit.Diamond, Suit.Club })
            for (int r = 3; r <= 15; r++)
                deck.Add(new Card(r, s));
        deck.Add(SmallJoker);
        deck.Add(BigJoker);
        return deck;
    }
}
