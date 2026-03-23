using System;

namespace OpenGame.GameModules.ShengJi;

/// <summary>
/// Trump categorisation for one round.
/// LevelRank  : which rank is the "level card" (级牌) this round, 2-14.
/// TrumpSuit  : which suit is the declared trump suit (主). None = not yet declared.
/// </summary>
public sealed class TrumpContext
{
    public int        LevelRank  { get; }
    public ShengJiSuit TrumpSuit { get; }

    public TrumpContext(int levelRank, ShengJiSuit trumpSuit)
    {
        LevelRank = levelRank;
        TrumpSuit = trumpSuit;
    }

    // ─── category ─────────────────────────────────────────────────────────────
    // Trump strength from highest: BigJoker > SmallJoker > LevelTrumpSuit >
    //   LevelNonTrumpSuit > normal TrumpSuit cards (by rank) > Plain (non-trump)

    public CardCategory GetCategory(ShengJiCard c)
    {
        if (c.IsBigJoker)   return CardCategory.BigJoker;
        if (c.IsSmallJoker) return CardCategory.SmallJoker;
        if (c.Rank == LevelRank)
            return c.Suit == TrumpSuit ? CardCategory.LevelTrumpSuit
                                       : CardCategory.LevelNonTrumpSuit;
        if (TrumpSuit != ShengJiSuit.None && c.Suit == TrumpSuit)
            return CardCategory.TrumpSuit;
        return CardCategory.Plain;
    }

    public bool IsTrump(ShengJiCard c) =>
        GetCategory(c) != CardCategory.Plain;

    /// Effective suit for follow-suit logic: all trump cards report TrumpSuit (or None).
    public ShengJiSuit GetEffectiveSuit(ShengJiCard c) =>
        IsTrump(c) ? TrumpSuit : c.Suit;

    // ─── ordering ─────────────────────────────────────────────────────────────

    /// Numeric trump order (higher = stronger). Only valid for trump cards.
    public int GetTrumpOrder(ShengJiCard c) => GetCategory(c) switch
    {
        CardCategory.BigJoker          => 1000,
        CardCategory.SmallJoker        => 999,
        CardCategory.LevelTrumpSuit    => 998,
        CardCategory.LevelNonTrumpSuit => 997,
        CardCategory.TrumpSuit         => c.Rank,   // 2–14; level rank already handled above
        _                              => -1
    };

    /// Returns the comparable rank of a card within its effective suit.
    /// For trump: uses GetTrumpOrder. For plain: uses Rank directly.
    public int GetOrderInSuit(ShengJiCard c) =>
        IsTrump(c) ? GetTrumpOrder(c) : c.Rank;

    /// Returns >0 if a beats b, <0 if b beats a, 0 if incomparable (different suit).
    public int Compare(ShengJiCard a, ShengJiCard b)
    {
        bool at = IsTrump(a), bt = IsTrump(b);
        if (at != bt)        return at ? 1 : -1;          // trump beats non-trump
        if (at)              return GetTrumpOrder(a) - GetTrumpOrder(b);
        if (a.Suit == b.Suit) return a.Rank - b.Rank;
        return 0; // different non-trump suits: incomparable
    }

    // ─── tractor helpers ──────────────────────────────────────────────────────

    /// Position of a card within its effective suit for tractor adjacency.
    /// Within trump: BigJoker=1000, SmallJoker=999, LevelTrump=998, LevelNonTrump=997,
    ///   then trump-suit cards by rank (2-14, skipping level rank).
    /// Within plain suit: rank 2-14, skipping level rank.
    /// Pair positions MUST be consecutive (no gaps) to form a tractor.
    public int GetTractorPosition(ShengJiCard c)
    {
        if (IsTrump(c)) return GetTrumpOrder(c);
        // For plain suit: remove the "hole" left by the level rank
        int rank = c.Rank;
        if (rank > LevelRank) rank--; // shift down to close the gap
        return rank;
    }
}

public enum CardCategory
{
    BigJoker,
    SmallJoker,
    LevelTrumpSuit,     // level-rank card of the trump suit — highest non-joker trump
    LevelNonTrumpSuit,  // level-rank card of any non-trump suit — all equal strength
    TrumpSuit,          // other trump-suit cards (non-level)
    Plain               // ordinary non-trump cards
}
