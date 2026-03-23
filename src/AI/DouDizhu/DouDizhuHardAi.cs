using System;
using System.Collections.Generic;
using System.Linq;
using OpenGame.Core.Models;
using OpenGame.GameModules.DouDizhu;

namespace OpenGame.AI.DouDizhu;

/// <summary>
/// Hard AI:
/// - stronger bidding by weighted hand score
/// - combo-first leading (sequence > pair > single)
/// - conservative bomb usage (save bomb unless near-end pressure)
/// </summary>
public sealed class DouDizhuHardAi : IDouDizhuAi
{
    public DifficultyLevel Difficulty => DifficultyLevel.Hard;

    public GameAction DecideWithState(DouDizhuState state, int seat, int seed) =>
        state.Phase switch
        {
            DouDizhuPhase.Bidding => DecideBid(state, seat),
            DouDizhuPhase.Playing => DecidePlay(state, seat, seed),
            _ => MakePass(seat)
        };

    private static GameAction DecideBid(DouDizhuState state, int seat)
    {
        int score = EvaluateHand(state.Hands[seat]);
        int bid = score switch
        {
            >= 18 => 3,
            >= 12 => 2,
            >= 6  => 1,
            _     => 0
        };
        if (bid <= state.HighestBid) bid = 0;
        return new GameAction
        {
            ActionType = "CallScore",
            ActorSeat = seat,
            Payload = new Dictionary<string, object> { ["Score"] = bid }
        };
    }

    private static int EvaluateHand(List<Card> hand)
    {
        var groups = hand.GroupBy(c => c.Rank).ToDictionary(g => g.Key, g => g.Count());
        int score = 0;
        score += groups.Values.Count(v => v == 4) * 8;                         // bomb
        score += (groups.ContainsKey(16) && groups.ContainsKey(17)) ? 12 : 0;  // rocket
        score += groups.GetValueOrDefault(15, 0) * 4;                           // 2
        score += groups.GetValueOrDefault(14, 0) * 3;                           // A
        score += groups.Values.Count(v => v >= 3) * 2;
        score += groups.Values.Count(v => v >= 2);
        score += TryFindBestSequence(groups.Keys).Count >= 5 ? 3 : 0;
        return score;
    }

    private static GameAction DecidePlay(DouDizhuState state, int seat, int seed)
    {
        var hand = state.Hands[seat];
        bool isLead = state.TableLeaderSeat == seat;

        return isLead
            ? DecideLead(hand, seat)
            : DecideFollow(state, seat, seed);
    }

    private static GameAction DecideLead(List<Card> hand, int seat)
    {
        var groups = hand.GroupBy(c => c.Rank).ToDictionary(g => g.Key, g => g.ToList());

        // 1) Prefer a long sequence to shrink hand quickly.
        var seqRanks = TryFindBestSequence(groups.Keys);
        if (seqRanks.Count >= 5)
        {
            var seq = seqRanks.Select(r => groups[r][0]).ToList();
            return MakePlay(seq, seat);
        }

        // 2) Then pair.
        var pair = groups.Where(kv => kv.Value.Count >= 2)
                         .OrderBy(kv => kv.Key)
                         .Select(kv => kv.Value.Take(2).ToList())
                         .FirstOrDefault();
        if (pair is not null)
            return MakePlay(pair, seat);

        // 3) Lowest single.
        var single = hand.OrderBy(c => c.Rank).First();
        return MakePlay(new List<Card> { single }, seat);
    }

    private static GameAction DecideFollow(DouDizhuState state, int seat, int seed)
    {
        var hand = state.Hands[seat];
        var (t, tr) = HandClassifier.Classify(state.TableCards);
        var groups = hand.GroupBy(c => c.Rank).ToDictionary(g => g.Key, g => g.ToList());

        List<Card>? candidate = t switch
        {
            HandType.Single => groups.Where(kv => kv.Key > tr)
                                     .OrderBy(kv => kv.Key)
                                     .Select(kv => kv.Value.Take(1).ToList())
                                     .FirstOrDefault(),
            HandType.Pair   => groups.Where(kv => kv.Value.Count >= 2 && kv.Key > tr)
                                     .OrderBy(kv => kv.Key)
                                     .Select(kv => kv.Value.Take(2).ToList())
                                     .FirstOrDefault(),
            HandType.Triple => groups.Where(kv => kv.Value.Count >= 3 && kv.Key > tr)
                                     .OrderBy(kv => kv.Key)
                                     .Select(kv => kv.Value.Take(3).ToList())
                                     .FirstOrDefault(),
            HandType.Sequence => FindHigherSequence(groups, state.TableCards.Count, tr),
            _ => null
        };

        if (candidate is not null && PlayValidator.CanBeat(state.TableCards, candidate, state.TableLeaderSeat, seat))
            return MakePlay(candidate, seat);

        bool shouldBomb = ShouldUseBomb(state, seat);
        if (shouldBomb && t != HandType.RocketBomb)
        {
            var bomb = groups.Where(kv => kv.Value.Count == 4)
                             .OrderBy(kv => kv.Key)
                             .Select(kv => kv.Value)
                             .FirstOrDefault();
            if (bomb is not null)
                return MakePlay(bomb, seat);
        }

        if (shouldBomb && hand.Any(c => c.Rank == 16) && hand.Any(c => c.Rank == 17))
        {
            var rocket = new List<Card>
            {
                hand.First(c => c.Rank == 16),
                hand.First(c => c.Rank == 17)
            };
            return MakePlay(rocket, seat);
        }

        return MakePass(seat);
    }

    private static bool ShouldUseBomb(DouDizhuState state, int seat)
    {
        int left = state.Hands[seat].Count;
        int next = (seat + 1) % 3;
        int prev = (seat + 2) % 3;

        // Aggressive near end, or when any opponent is almost out.
        return left <= 5 || state.Hands[next].Count <= 2 || state.Hands[prev].Count <= 2;
    }

    private static List<int> TryFindBestSequence(IEnumerable<int> ranks)
    {
        var seqRanks = ranks.Where(r => r is >= 3 and <= 14).Distinct().OrderBy(r => r).ToList();
        if (seqRanks.Count < 5) return new List<int>();

        var best = new List<int>();
        var cur = new List<int> { seqRanks[0] };
        for (int i = 1; i < seqRanks.Count; i++)
        {
            if (seqRanks[i] == seqRanks[i - 1] + 1)
            {
                cur.Add(seqRanks[i]);
            }
            else
            {
                if (cur.Count > best.Count) best = new List<int>(cur);
                cur = new List<int> { seqRanks[i] };
            }
        }
        if (cur.Count > best.Count) best = cur;
        return best;
    }

    private static List<Card>? FindHigherSequence(Dictionary<int, List<Card>> groups, int len, int tablePrimary)
    {
        var ranks = groups.Keys.Where(r => r is >= 3 and <= 14).OrderBy(r => r).ToList();
        for (int i = 0; i + len <= ranks.Count; i++)
        {
            bool consecutive = true;
            for (int j = 1; j < len; j++)
            {
                if (ranks[i + j] != ranks[i + j - 1] + 1)
                {
                    consecutive = false;
                    break;
                }
            }
            if (!consecutive) continue;
            int end = ranks[i + len - 1];
            if (end <= tablePrimary) continue;
            return ranks.Skip(i).Take(len).Select(r => groups[r][0]).ToList();
        }
        return null;
    }

    private static GameAction MakePlay(List<Card> cards, int seat) => new()
    {
        ActionType = "Play",
        ActorSeat = seat,
        Payload = new Dictionary<string, object> { ["Cards"] = cards }
    };

    private static GameAction MakePass(int seat) => new()
    {
        ActionType = "Pass",
        ActorSeat = seat,
        Payload = new Dictionary<string, object>()
    };
}
