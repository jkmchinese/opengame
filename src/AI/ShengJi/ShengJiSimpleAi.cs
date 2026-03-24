using System;
using System.Collections.Generic;
using System.Linq;
using OpenGame.Core.Models;
using OpenGame.GameModules.ShengJi;

namespace OpenGame.AI.ShengJi;

/// <summary>
/// Simple deterministic AI for Sheng Ji (升级).
/// - TrumpDeclaration : always Pass
/// - KittyExchange    : discard the 8 lowest-value cards (prefer non-trump, non-point)
/// - Playing          : lead with lowest non-trump single; follow with minimum legal cards
/// </summary>
public sealed class ShengJiSimpleAi
{
    public GameAction Decide(ShengJiState state, int seat, int seed)
    {
        return state.Phase switch
        {
            ShengJiPhase.TrumpDeclaration => PassDeclaration(seat),
            ShengJiPhase.KittyExchange    => ExchangeKitty(state, seat),
            ShengJiPhase.Playing          => DecidePlay(state, seat),
            _ => new GameAction { ActionType = "Pass", ActorSeat = seat }
        };
    }

    // ─── TrumpDeclaration ─────────────────────────────────────────────────────

    private static GameAction PassDeclaration(int seat) =>
        new() { ActionType = "PassDeclaration", ActorSeat = seat };

    // ─── KittyExchange ────────────────────────────────────────────────────────

    private static GameAction ExchangeKitty(ShengJiState state, int seat)
    {
        // Build the combined hand (current 25 + kitty 8)
        var fullHand = state.Hands[seat].Concat(state.Kitty).ToList();

        // Discard preference: non-trump first, then zero-point, then lowest rank
        var discard = fullHand
            .OrderBy(c => state.Trump.IsTrump(c) ? 1 : 0)
            .ThenBy(c => c.PointValue)
            .ThenBy(c => c.Rank)
            .Take(8)
            .ToList();

        return new GameAction
        {
            ActionType = "ExchangeKitty",
            ActorSeat  = seat,
            Payload    = new Dictionary<string, object> { ["Cards"] = discard }
        };
    }

    // ─── Playing ──────────────────────────────────────────────────────────────

    private static GameAction DecidePlay(ShengJiState state, int seat)
    {
        var hand      = state.Hands[seat];
        bool isLeader = state.TrickPlayed == 0;

        var chosen = isLeader
            ? LeadCards(hand, state.Trump)
            : FollowCards(hand, state.CurrentTrick[state.LeadSeat]!, state.Trump);

        return new GameAction
        {
            ActionType = "Play",
            ActorSeat  = seat,
            Payload    = new Dictionary<string, object> { ["Cards"] = chosen }
        };
    }

    private static List<ShengJiCard> LeadCards(List<ShengJiCard> hand, TrumpContext trump)
    {
        // Play the single lowest non-trump card; fall back to lowest trump if none
        var nonTrump = hand.Where(c => !trump.IsTrump(c)).OrderBy(c => c.Rank).ToList();
        if (nonTrump.Count > 0)
            return new List<ShengJiCard> { nonTrump[0] };

        var lowestTrump = hand.OrderBy(c => trump.GetOrderInSuit(c)).First();
        return new List<ShengJiCard> { lowestTrump };
    }

    private static List<ShengJiCard> FollowCards(
        List<ShengJiCard> hand, ShengJiPlay led, TrumpContext trump)
    {
        int needed  = led.CardCount;
        var ledSuit = led.EffectiveSuit;

        // Collect cards matching the led effective suit, weakest first
        var suitCards = hand
            .Where(c => trump.GetEffectiveSuit(c) == ledSuit)
            .OrderBy(c => trump.GetOrderInSuit(c))
            .ToList();

        var result = new List<ShengJiCard>(suitCards.Take(needed));

        // Supplement to reach needed count: prefer non-trump, zero-point, low-rank
        if (result.Count < needed)
        {
            var extras = hand
                .Except(result)
                .OrderBy(c => trump.IsTrump(c) ? 1 : 0)
                .ThenBy(c => c.PointValue)
                .ThenBy(c => c.Rank)
                .Take(needed - result.Count);
            result.AddRange(extras);
        }

        return result;
    }
}
