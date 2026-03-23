using System.Collections.Generic;
using System.Linq;
using OpenGame.Core.Models;
using OpenGame.GameModules.DouDizhu;

namespace OpenGame.AI.DouDizhu;

public sealed class DouDizhuNormalAi : IDouDizhuAi
{
    public DifficultyLevel Difficulty => DifficultyLevel.Normal;

    // ─── generic IAiPolicy stub ───────────────────────────────────────────────
    public GameAction Decide(GameSnapshot snapshot, int seatIndex, int seed) =>
        new() { ActionType = "Pass", ActorSeat = seatIndex };

    // ─── main decision ────────────────────────────────────────────────────────
    public GameAction DecideWithState(DouDizhuState state, int seat, int seed) =>
        state.Phase switch
        {
            DouDizhuPhase.Bidding => DecideBid(state, seat),
            DouDizhuPhase.Playing => DecidePlay(state, seat),
            _ => MakePass(seat)
        };

    // ─── bidding ──────────────────────────────────────────────────────────────
    private static GameAction DecideBid(DouDizhuState state, int seat)
    {
        int strength = EvaluateHand(state.Hands[seat]);
        int bid = strength switch { >= 13 => 3, >= 8 => 2, >= 4 => 1, _ => 0 };
        if (bid <= state.HighestBid) bid = 0;
        return new GameAction
        {
            ActionType = "CallScore",
            ActorSeat  = seat,
            Payload    = new Dictionary<string, object> { ["Score"] = bid }
        };
    }

    private static int EvaluateHand(List<Card> hand)
    {
        var groups = hand.GroupBy(c => c.Rank).ToDictionary(g => g.Key, g => g.Count());
        int score = 0;
        score += groups.Values.Count(v => v == 4) * 6;          // bombs
        if (groups.ContainsKey(16) && groups.ContainsKey(17)) score += 9; // rocket
        score += groups.GetValueOrDefault(15, 0) * 3;            // 2s
        score += groups.GetValueOrDefault(14, 0) * 2;            // Aces
        score += groups.Values.Count(v => v >= 2);               // any pair+
        return score;
    }

    // ─── playing ──────────────────────────────────────────────────────────────
    private static GameAction DecidePlay(DouDizhuState state, int seat) =>
        state.TableLeaderSeat == seat
            ? DecideLead(state, seat)
            : DecideFollow(state, seat);

    private static GameAction DecideLead(DouDizhuState state, int seat)
    {
        var hand   = state.Hands[seat];
        var groups = hand.GroupBy(c => c.Rank)
                         .ToDictionary(g => g.Key, g => g.ToList());

        // Prefer clearing pairs, then singles (smallest first)
        var firstPair = groups.Where(kv => kv.Value.Count >= 2)
                              .OrderBy(kv => kv.Key)
                              .Select(kv => kv.Value)
                              .FirstOrDefault();
        if (firstPair is not null)
            return MakePlay(firstPair.Take(2).ToList(), seat);

        var lowest = hand.OrderBy(c => c.Rank).First();
        return MakePlay(new List<Card> { lowest }, seat);
    }

    private static GameAction DecideFollow(DouDizhuState state, int seat)
    {
        var (tableType, tableRank) = HandClassifier.Classify(state.TableCards);
        var groups = state.Hands[seat]
                          .GroupBy(c => c.Rank)
                          .ToDictionary(g => g.Key, g => g.ToList());

        List<Card>? best = tableType switch
        {
            HandType.Single => groups
                .Where(kv => kv.Key > tableRank)
                .OrderBy(kv => kv.Key)
                .Select(kv => kv.Value.Take(1).ToList())
                .Cast<List<Card>?>()
                .FirstOrDefault(),

            HandType.Pair => groups
                .Where(kv => kv.Value.Count >= 2 && kv.Key > tableRank)
                .OrderBy(kv => kv.Key)
                .Select(kv => kv.Value.Take(2).ToList())
                .Cast<List<Card>?>()
                .FirstOrDefault(),

            HandType.Triple => groups
                .Where(kv => kv.Value.Count >= 3 && kv.Key > tableRank)
                .OrderBy(kv => kv.Key)
                .Select(kv => kv.Value.Take(3).ToList())
                .Cast<List<Card>?>()
                .FirstOrDefault(),

            _ => null
        };

        // Fall back to bomb (not vs rocket)
        if (best is null && tableType != HandType.RocketBomb)
        {
            var bomb = groups.Where(kv => kv.Value.Count == 4)
                             .OrderBy(kv => kv.Key)
                             .Select(kv => kv.Value)
                             .FirstOrDefault();
            if (bomb is not null) best = bomb;
        }

        // Fall back to rocket
        if (best is null)
        {
            var hand = state.Hands[seat];
            if (hand.Any(c => c.Rank == 16) && hand.Any(c => c.Rank == 17))
                best = new List<Card> { hand.First(c => c.Rank == 16), hand.First(c => c.Rank == 17) };
        }

        return best is not null ? MakePlay(best, seat) : MakePass(seat);
    }

    private static GameAction MakePlay(List<Card> cards, int seat) =>
        new() { ActionType = "Play", ActorSeat = seat,
                Payload = new Dictionary<string, object> { ["Cards"] = cards } };

    private static GameAction MakePass(int seat) =>
        new() { ActionType = "Pass", ActorSeat = seat,
                Payload = new Dictionary<string, object>() };
}
