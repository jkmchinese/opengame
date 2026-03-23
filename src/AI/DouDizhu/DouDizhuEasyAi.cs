using System.Collections.Generic;
using System.Linq;
using OpenGame.AI.Interfaces;
using OpenGame.Core.Models;
using OpenGame.GameModules.DouDizhu;

namespace OpenGame.AI.DouDizhu;

/// <summary>
/// Easy AI: always bids 1, plays the lowest-rank single card it can legally play.
/// Falls back to Pass when following and nothing beats the table.
/// </summary>
public sealed class DouDizhuEasyAi : IAiPolicy, IDouDizhuAi
{
    public DifficultyLevel Difficulty => DifficultyLevel.Easy;

    // ─── IAiPolicy stub ───────────────────────────────────────────────────────
    public GameAction Decide(GameSnapshot snapshot, int seatIndex, int seed) =>
        new() { ActionType = "Pass", ActorSeat = seatIndex };

    // ─── IDouDizhuAi ─────────────────────────────────────────────────────────
    public GameAction DecideWithState(DouDizhuState state, int seat, int seed) =>
        state.Phase switch
        {
            DouDizhuPhase.Bidding => DecideBid(seat),
            DouDizhuPhase.Playing => DecidePlay(state, seat, seed),
            _ => MakePass(seat)
        };

    // ─── bidding: always tries to bid 1 ──────────────────────────────────────
    private static GameAction DecideBid(int seat) =>
        new()
        {
            ActionType = "CallScore",
            ActorSeat  = seat,
            Payload    = new Dictionary<string, object> { ["Score"] = 1 }
        };

    // ─── playing ──────────────────────────────────────────────────────────────
    private static GameAction DecidePlay(DouDizhuState state, int seat, int seed)
    {
        var rng    = new System.Random(seed ^ (state.TurnNumber * 1000 + seat));
        var hand   = state.Hands[seat];
        bool isLeader = state.TableLeaderSeat == seat;

        if (isLeader)
        {
            // Play the lowest-rank card
            var lowest = hand.OrderBy(c => c.Rank).ThenBy(_ => rng.Next()).First();
            return MakePlay(new List<Card> { lowest }, seat);
        }

        // Try to beat the table with any single card (lowest first)
        foreach (var card in hand.OrderBy(c => c.Rank))
        {
            var candidate = new List<Card> { card };
            if (PlayValidator.CanBeat(state.TableCards, candidate,
                                      state.TableLeaderSeat, seat))
                return MakePlay(candidate, seat);
        }
        return MakePass(seat);
    }

    private static GameAction MakePlay(List<Card> cards, int seat) =>
        new() { ActionType = "Play", ActorSeat = seat,
                Payload    = new Dictionary<string, object> { ["Cards"] = cards } };

    private static GameAction MakePass(int seat) =>
        new() { ActionType = "Pass", ActorSeat = seat,
                Payload    = new Dictionary<string, object>() };
}
