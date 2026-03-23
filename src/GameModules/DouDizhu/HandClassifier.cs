using System.Collections.Generic;
using System.Linq;

namespace OpenGame.GameModules.DouDizhu;

/// <summary>
/// Classifies a set of cards into a HandType and returns the primary rank
/// (the rank that determines beat-ability within the same type).
/// </summary>
public static class HandClassifier
{
    public static (HandType Type, int PrimaryRank) Classify(IReadOnlyList<Card> cards)
    {
        if (cards.Count == 0) return (HandType.Invalid, 0);

        // Rocket
        if (cards.Count == 2 &&
            cards.Any(c => c.Rank == 16) &&
            cards.Any(c => c.Rank == 17))
            return (HandType.RocketBomb, 17);

        // Group cards by rank
        var groups = cards
            .GroupBy(c => c.Rank)
            .OrderByDescending(g => g.Count())
            .ThenByDescending(g => g.Key)
            .ToList();

        int n = cards.Count;
        int maxGroup = groups[0].Count();

        // Bomb
        if (n == 4 && maxGroup == 4)
            return (HandType.Bomb, groups[0].Key);

        // Single
        if (n == 1) return (HandType.Single, cards[0].Rank);

        // Pair
        if (n == 2 && maxGroup == 2) return (HandType.Pair, groups[0].Key);

        // Triple
        if (n == 3 && maxGroup == 3) return (HandType.Triple, groups[0].Key);

        // Triple + 1
        if (n == 4 && maxGroup == 3) return (HandType.TriplePlusSingle, groups[0].Key);

        // Triple + pair
        if (n == 5 && maxGroup == 3 && groups[1].Count() == 2)
            return (HandType.TriplePlusPair, groups[0].Key);

        // Sequence (5–12 cards, all distinct ranks, consecutive, no 2 or Joker)
        if (n >= 5 && groups.All(g => g.Count() == 1))
        {
            var ranks = cards.Select(c => c.Rank).OrderBy(r => r).ToList();
            if (ranks.All(r => r <= 14) && IsConsecutive(ranks))
                return (HandType.Sequence, ranks.Last());
        }

        // Sequence of pairs (连对 6–20 cards)
        if (n >= 6 && n % 2 == 0 && groups.All(g => g.Count() == 2))
        {
            var ranks = groups.Select(g => g.Key).OrderBy(r => r).ToList();
            if (ranks.All(r => r <= 14) && IsConsecutive(ranks))
                return (HandType.SequencePair, ranks.Last());
        }

        // Airplane without wings (飞机)
        int tripleCount = groups.Count(g => g.Count() == 3);
        if (n == tripleCount * 3 && tripleCount >= 2)
        {
            var ranks = groups.Where(g => g.Count() == 3).Select(g => g.Key).OrderBy(r => r).ToList();
            if (ranks.All(r => r <= 14) && IsConsecutive(ranks))
                return (HandType.Airplane, ranks.Last());
        }

        // Airplane + singles
        if (tripleCount >= 2 && n == tripleCount * 4)
        {
            var tripleRanks = groups.Where(g => g.Count() == 3).Select(g => g.Key).OrderBy(r => r).ToList();
            if (tripleRanks.All(r => r <= 14) && IsConsecutive(tripleRanks))
                return (HandType.AirplanePlusSingles, tripleRanks.Last());
        }

        // Airplane + pairs
        if (tripleCount >= 2 && n == tripleCount * 5)
        {
            var tripleRanks = groups.Where(g => g.Count() == 3).Select(g => g.Key).OrderBy(r => r).ToList();
            if (tripleRanks.All(r => r <= 14) && IsConsecutive(tripleRanks))
                return (HandType.AirplanePlusPairs, tripleRanks.Last());
        }

        return (HandType.Invalid, 0);
    }

    private static bool IsConsecutive(List<int> sortedRanks)
    {
        for (int i = 1; i < sortedRanks.Count; i++)
            if (sortedRanks[i] != sortedRanks[i - 1] + 1) return false;
        return true;
    }
}
