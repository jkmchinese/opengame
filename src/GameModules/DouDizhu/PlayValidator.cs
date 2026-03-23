using System.Collections.Generic;

namespace OpenGame.GameModules.DouDizhu;

/// <summary>
/// Validates whether a candidate play legally beats the current table play.
/// Rules:
///   - Rocket beats everything.
///   - Bomb beats any non-bomb non-rocket, or a lower bomb.
///   - Otherwise type must match and primary rank must be higher.
/// </summary>
public static class PlayValidator
{
    /// <summary>
    /// Returns true if <paramref name="candidate"/> beats <paramref name="table"/>.
    /// Pass by supplying an empty candidate list.
    /// </summary>
    public static bool CanBeat(
        IReadOnlyList<Card> table,
        IReadOnlyList<Card> candidate,
        int activeLeaderSeat,
        int currentSeat)
    {
        // Leading a new trick: any valid non-empty hand is legal
        if (activeLeaderSeat == currentSeat)
            return candidate.Count > 0 &&
                   HandClassifier.Classify(candidate).Type != HandType.Invalid;

        // Pass is always allowed (empty candidate)
        if (candidate.Count == 0) return true;

        var (tableType, tableRank) = HandClassifier.Classify(table);
        var (candidateType, candidateRank) = HandClassifier.Classify(candidate);

        if (candidateType == HandType.Invalid) return false;

        // Rocket beats everything
        if (candidateType == HandType.RocketBomb) return true;

        // Bomb beats any non-bomb / non-rocket
        if (candidateType == HandType.Bomb)
        {
            if (tableType == HandType.RocketBomb) return false;
            if (tableType == HandType.Bomb) return candidateRank > tableRank;
            return true;
        }

        // Non-bomb cannot beat bomb or rocket
        if (tableType is HandType.Bomb or HandType.RocketBomb) return false;

        // Types must match and candidate size must match table size
        if (candidateType != tableType) return false;
        if (candidate.Count != table.Count) return false;

        return candidateRank > tableRank;
    }
}
