using System.Collections.Generic;
using System.Linq;

namespace OpenGame.GameModules.ShengJi;

/// <summary>
/// Validates whether a candidate play is legal given the current trick context.
/// Rules:
///  1. Candidate card count must equal the led card count.
///  2. Follow-suit: if the player's hand contains any card of the led effective suit,
///     they MUST use as many of that suit as the trick demands (up to all of them).
///  3. Beating: a play "beats" the current winner when it has higher order in
///     the same suit, or when it plays trump against a non-trump lead.
/// </summary>
public static class ShengJiPlayValidator
{
    // ─── follow-suit check ────────────────────────────────────────────────────

    /// Returns true if the candidate play legally follows the led play.
    /// <param name="hand">The player's full current hand (before removing these cards).</param>
    /// <param name="led">The play that opened this trick.</param>
    /// <param name="candidate">What the player wants to play.</param>
    /// <param name="trump">Trump context for this round.</param>
    public static bool IsLegalFollow(
        List<ShengJiCard> hand,
        ShengJiPlay       led,
        ShengJiPlay       candidate,
        TrumpContext      trump)
    {
        if (candidate.CardCount != led.CardCount) return false;

        var ledSuit    = led.EffectiveSuit;
        int suitCountInHand = hand.Count(c => trump.GetEffectiveSuit(c) == ledSuit);

        // How many of the led suit appear in the candidate play
        int suitInPlay = candidate.Cards.Count(c => trump.GetEffectiveSuit(c) == ledSuit);

        // Player must use as many of the led suit as possible (capped at trick size)
        int required = System.Math.Min(suitCountInHand, led.CardCount);
        return suitInPlay >= required;
    }

    // ─── beating check ────────────────────────────────────────────────────────

    /// Does <paramref name="challenger"/> beat the current in-trick winner <paramref name="current"/>?
    /// <param name="led">The opening play of the trick (defines suit and type).</param>
    public static bool Beats(ShengJiPlay challenger, ShengJiPlay current,
                             ShengJiPlay led, TrumpContext trump)
    {
        if (challenger.CardCount != led.CardCount) return false;

        bool ledIsTrump  = led.EffectiveSuit == trump.TrumpSuit;
        bool challIsTrump = challenger.EffectiveSuit == trump.TrumpSuit;
        bool currIsTrump  = current.EffectiveSuit == trump.TrumpSuit;

        // Non-trump played into a trump trick → cannot beat
        if (ledIsTrump && !challIsTrump) return false;

        // Trump beats non-trump (or higher trump beats lower trump)
        if (challIsTrump && !currIsTrump) return true;

        // Both trump: check type hierarchy
        if (challIsTrump && currIsTrump)
            return BeatsSameGroup(challenger, current, led.Type);

        // Both non-trump in same suit
        if (challenger.EffectiveSuit == led.EffectiveSuit &&
            current.EffectiveSuit    == led.EffectiveSuit)
            return BeatsSameGroup(challenger, current, led.Type);

        // Challenger is a different plain suit → cannot beat
        return false;
    }

    // ─── same-group comparison ────────────────────────────────────────────────

    private static bool BeatsSameGroup(ShengJiPlay challenger, ShengJiPlay current,
                                       ShengJiPlayType ledType)
    {
        // Type must match led type (or at minimum challenger type must match)
        if (challenger.Type != current.Type) return false;

        return ledType switch
        {
            ShengJiPlayType.Single  => challenger.LeadOrder > current.LeadOrder,
            ShengJiPlayType.Pair    => challenger.LeadOrder > current.LeadOrder,
            ShengJiPlayType.Tractor =>
                challenger.PairCount >= current.PairCount &&
                challenger.LeadOrder > current.LeadOrder,
            _ => false
        };
    }

    // ─── determine trick winner ───────────────────────────────────────────────

    /// Determine which of the 4 plays wins the trick (0-indexed seats).
    /// Returns the seat index of the winner.
    public static int GetTrickWinner(ShengJiPlay?[] plays, int leadSeat, TrumpContext trump)
    {
        var led     = plays[leadSeat];
        int winner  = leadSeat;
        var current = led;

        for (int i = 1; i < plays.Length; i++)
        {
            int seat = (leadSeat + i) % plays.Length;
            if (plays[seat] != null && led != null && current != null &&
                Beats(plays[seat]!, current, led, trump))
            {
                winner  = seat;
                current = plays[seat];
            }
        }
        return winner;
    }

    // ─── count points in a set of cards ───────────────────────────────────────

    public static int CountPoints(IEnumerable<ShengJiCard> cards)
    {
        int pts = 0;
        foreach (var c in cards) pts += c.PointValue;
        return pts;
    }
}
