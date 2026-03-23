using System.Collections.Generic;
using System.Linq;

namespace OpenGame.GameModules.ShengJi;

// ─── play types ───────────────────────────────────────────────────────────────

public enum ShengJiPlayType
{
    Single,   // 1 card
    Pair,     // 2 cards: same rank+suit (2 copies)
    Tractor,  // 2N cards: N≥2 consecutive pairs in same suit group
    Mixed,    // multi-card combo that doesn't fit tractor (still valid as lead)
    Invalid
}

// ─── result of classifying a play ────────────────────────────────────────────

public sealed class ShengJiPlay
{
    public List<ShengJiCard> Cards         { get; }
    public ShengJiPlayType   Type          { get; }
    public ShengJiSuit       EffectiveSuit { get; } // effective suit group of the play
    public int               LeadOrder     { get; } // trump-order or rank of the lowest pair/card
    public int               PairCount     { get; } // tractor length; 1 for Single/Pair

    public ShengJiPlay(List<ShengJiCard> cards, ShengJiPlayType type,
                       ShengJiSuit effectiveSuit, int leadOrder, int pairCount = 1)
    {
        Cards         = cards;
        Type          = type;
        EffectiveSuit = effectiveSuit;
        LeadOrder     = leadOrder;
        PairCount     = pairCount;
    }

    public int CardCount => Cards.Count;
}

// ─── classifier ──────────────────────────────────────────────────────────────

public static class ShengJiPlayClassifier
{
    /// Classify a list of cards from a player's hand into a ShengJiPlay.
    /// Returns Invalid if the cards cannot form a legal single-suit play.
    public static ShengJiPlay Classify(List<ShengJiCard> cards, TrumpContext trump)
    {
        if (cards == null || cards.Count == 0)
            return new ShengJiPlay(cards ?? new List<ShengJiCard>(), ShengJiPlayType.Invalid,
                                   ShengJiSuit.None, 0);

        // All cards must share the same effective suit
        var firstSuit = trump.GetEffectiveSuit(cards[0]);
        if (cards.Any(c => trump.GetEffectiveSuit(c) != firstSuit))
            return new ShengJiPlay(cards, ShengJiPlayType.Invalid, ShengJiSuit.None, 0);

        int n = cards.Count;

        if (n == 1)
            return new ShengJiPlay(cards, ShengJiPlayType.Single, firstSuit,
                                   trump.GetOrderInSuit(cards[0]));

        if (n == 2)
        {
            if (IsPair(cards[0], cards[1], trump))
                return new ShengJiPlay(cards, ShengJiPlayType.Pair, firstSuit,
                                       trump.GetOrderInSuit(cards[0]));
            // Two non-pair cards of same suit → Mixed (still valid as a lead)
            return new ShengJiPlay(cards, ShengJiPlayType.Mixed, firstSuit,
                                   trump.GetOrderInSuit(cards.OrderBy(trump.GetOrderInSuit).First()));
        }

        // Try tractor: n must be even
        if (n % 2 == 0)
        {
            var tractorPlay = TryClassifyTractor(cards, trump, firstSuit);
            if (tractorPlay != null) return tractorPlay;
        }

        // Fallback: Mixed (player is dumping multiple cards in one go)
        int minOrder = cards.Min(trump.GetOrderInSuit);
        return new ShengJiPlay(cards, ShengJiPlayType.Mixed, firstSuit, minOrder);
    }

    public static bool IsPair(ShengJiCard a, ShengJiCard b, TrumpContext trump)
    {
        // Two jokers of the same face → pair
        if (a.IsJoker && b.IsJoker && a.Rank == b.Rank)
            return a.Copy != b.Copy;

        // Two level cards of the same NON-trump suit → they share LevelNonTrumpSuit category
        if (a.Rank == trump.LevelRank && b.Rank == trump.LevelRank &&
            trump.GetCategory(a) == CardCategory.LevelNonTrumpSuit &&
            trump.GetCategory(b) == CardCategory.LevelNonTrumpSuit &&
            a.Suit == b.Suit)
            return a.Copy != b.Copy;

        // Normal pair: same rank + same suit, different copies
        return a.Rank == b.Rank && a.Suit == b.Suit && a.Copy != b.Copy;
    }

    // ─── tractor helpers ─────────────────────────────────────────────────────

    private static ShengJiPlay? TryClassifyTractor(
        List<ShengJiCard> cards, TrumpContext trump, ShengJiSuit suit)
    {
        // Group into pairs by tractor position
        var byPosition = new Dictionary<int, List<ShengJiCard>>();
        foreach (var c in cards)
        {
            int pos = trump.GetTractorPosition(c);
            if (!byPosition.TryGetValue(pos, out var list))
                byPosition[pos] = list = new List<ShengJiCard>();
            list.Add(c);
        }

        // Every position must have exactly 2 cards that form a pair
        foreach (var kv in byPosition)
        {
            if (kv.Value.Count != 2) return null;
            if (!IsPair(kv.Value[0], kv.Value[1], trump)) return null;
        }

        // Positions must be consecutive integers
        var positions = byPosition.Keys.OrderBy(x => x).ToList();
        for (int i = 1; i < positions.Count; i++)
            if (positions[i] != positions[i - 1] + 1) return null;

        int pairCount = positions.Count;
        return pairCount >= 2
            ? new ShengJiPlay(cards, ShengJiPlayType.Tractor, suit, positions[0], pairCount)
            : null;
    }
}
