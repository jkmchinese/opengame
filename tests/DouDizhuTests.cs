using System.Collections.Generic;
using OpenGame.Core.Models;
using OpenGame.GameModules.DouDizhu;

namespace OpenGame.Tests;

/// <summary>
/// Registers and runs core DouDizhu rule tests via ReplayTestRunner.
/// To execute: call DouDizhuTests.Register() then ReplayTestRunner.RunAll().
/// </summary>
public static class DouDizhuTests
{
    public static void Register()
    {
        ReplayTestRunner.Register("Deck has 54 cards",              Test_DeckSize);
        ReplayTestRunner.Register("Deal gives 17+17+17+3",          Test_DealDistribution);
        ReplayTestRunner.Register("Single card classified",          Test_ClassifySingle);
        ReplayTestRunner.Register("Pair classified",                 Test_ClassifyPair);
        ReplayTestRunner.Register("Sequence 5 classified",           Test_ClassifySeq5);
        ReplayTestRunner.Register("Bomb classified",                 Test_ClassifyBomb);
        ReplayTestRunner.Register("Rocket classified",               Test_ClassifyRocket);
        ReplayTestRunner.Register("Rocket beats bomb",               Test_RocketBeatsBomb);
        ReplayTestRunner.Register("Bomb beats single",               Test_BombBeatsSingle);
        ReplayTestRunner.Register("Higher single beats lower",       Test_SingleBeatsLower);
        ReplayTestRunner.Register("Same type lower rank cannot beat",Test_LowerCannotBeat);
        ReplayTestRunner.Register("Pass always legal (non-leader)",  Test_PassLegal);
        ReplayTestRunner.Register("Leader cannot pass",              Test_LeaderCannotPass);
        ReplayTestRunner.Register("Full bidding assigns landlord",   Test_BiddingAssignsLandlord);
        ReplayTestRunner.Register("Win empties hand",                Test_WinEmptiesHand);
        ReplayTestRunner.Register("Reset clears state",              Test_Reset);
    }

    // ── Card / Deck ───────────────────────────────────────────────────────────

    private static TestResult Test_DeckSize()
    {
        var deck = Card.BuildDeck();
        return deck.Count == 54 ? TestResult.Ok() : TestResult.Fail($"Expected 54, got {deck.Count}");
    }

    private static TestResult Test_DealDistribution()
    {
        var (h0, h1, h2, hole) = Deck.ShuffleAndDeal(42);
        if (h0.Count != 17) return TestResult.Fail($"h0={h0.Count}");
        if (h1.Count != 17) return TestResult.Fail($"h1={h1.Count}");
        if (h2.Count != 17) return TestResult.Fail($"h2={h2.Count}");
        if (hole.Count != 3) return TestResult.Fail($"hole={hole.Count}");
        return TestResult.Ok();
    }

    // ── HandClassifier ────────────────────────────────────────────────────────

    private static TestResult Test_ClassifySingle()
    {
        var (type, r) = HandClassifier.Classify(new[] { new Card(10, Suit.Spade) });
        return type == HandType.Single && r == 10 ? TestResult.Ok()
            : TestResult.Fail($"Got {type}/{r}");
    }

    private static TestResult Test_ClassifyPair()
    {
        var (type, _) = HandClassifier.Classify(new[] {
            new Card(8, Suit.Spade), new Card(8, Suit.Heart)
        });
        return type == HandType.Pair ? TestResult.Ok() : TestResult.Fail($"Got {type}");
    }

    private static TestResult Test_ClassifySeq5()
    {
        var cards = new[]
        {
            new Card(3, Suit.Spade), new Card(4, Suit.Heart),
            new Card(5, Suit.Diamond), new Card(6, Suit.Club), new Card(7, Suit.Spade)
        };
        var (type, r) = HandClassifier.Classify(cards);
        return type == HandType.Sequence && r == 7 ? TestResult.Ok()
            : TestResult.Fail($"Got {type}/{r}");
    }

    private static TestResult Test_ClassifyBomb()
    {
        var cards = new[]
        {
            new Card(9, Suit.Spade), new Card(9, Suit.Heart),
            new Card(9, Suit.Diamond), new Card(9, Suit.Club)
        };
        var (type, r) = HandClassifier.Classify(cards);
        return type == HandType.Bomb && r == 9 ? TestResult.Ok()
            : TestResult.Fail($"Got {type}/{r}");
    }

    private static TestResult Test_ClassifyRocket()
    {
        var (type, _) = HandClassifier.Classify(new[] { Card.SmallJoker, Card.BigJoker });
        return type == HandType.RocketBomb ? TestResult.Ok() : TestResult.Fail($"Got {type}");
    }

    // ── PlayValidator ─────────────────────────────────────────────────────────

    private static TestResult Test_RocketBeatsBomb()
    {
        var bomb   = new List<Card> { new(9,Suit.Spade),new(9,Suit.Heart),new(9,Suit.Diamond),new(9,Suit.Club) };
        var rocket = new List<Card> { Card.SmallJoker, Card.BigJoker };
        return PlayValidator.CanBeat(bomb, rocket, activeLeaderSeat: 0, currentSeat: 1)
            ? TestResult.Ok() : TestResult.Fail("Rocket should beat bomb");
    }

    private static TestResult Test_BombBeatsSingle()
    {
        var single = new List<Card> { new(14, Suit.Spade) };
        var bomb   = new List<Card> { new(9,Suit.Spade),new(9,Suit.Heart),new(9,Suit.Diamond),new(9,Suit.Club) };
        return PlayValidator.CanBeat(single, bomb, activeLeaderSeat: 0, currentSeat: 1)
            ? TestResult.Ok() : TestResult.Fail("Bomb should beat single");
    }

    private static TestResult Test_SingleBeatsLower()
    {
        var table = new List<Card> { new(7, Suit.Spade) };
        var cand  = new List<Card> { new(9, Suit.Heart) };
        return PlayValidator.CanBeat(table, cand, activeLeaderSeat: 0, currentSeat: 1)
            ? TestResult.Ok() : TestResult.Fail("Higher single should beat lower");
    }

    private static TestResult Test_LowerCannotBeat()
    {
        var table = new List<Card> { new(9, Suit.Spade) };
        var cand  = new List<Card> { new(7, Suit.Heart) };
        return !PlayValidator.CanBeat(table, cand, activeLeaderSeat: 0, currentSeat: 1)
            ? TestResult.Ok() : TestResult.Fail("Lower single should not beat higher");
    }

    private static TestResult Test_PassLegal()
    {
        var table = new List<Card> { new(9, Suit.Spade) };
        return PlayValidator.CanBeat(table, new List<Card>(), activeLeaderSeat: 0, currentSeat: 1)
            ? TestResult.Ok() : TestResult.Fail("Pass should always be legal for non-leader");
    }

    private static TestResult Test_LeaderCannotPass()
    {
        var table = new List<Card>();
        // currentSeat == leaderSeat, empty candidate = invalid
        return !PlayValidator.CanBeat(table, new List<Card>(), activeLeaderSeat: 1, currentSeat: 1)
            ? TestResult.Ok() : TestResult.Fail("Leader should not be able to pass with empty candidate");
    }

    // ── DouDizhuModule integration ────────────────────────────────────────────

    private static TestResult Test_BiddingAssignsLandlord()
    {
        var mod = new DouDizhuModule();
        mod.Init(DifficultyLevel.Easy);
        mod.StartMatch(seed: 1);
        var state = mod.InternalState;

        int bidder = state.ActiveSeat;

        // All three players bid 1, 2, 1 in order (seat bidder gets 2 and wins)
        mod.ApplyAction(new GameAction { ActionType = "CallScore", ActorSeat = bidder,
            Payload = new Dictionary<string,object>{["Score"]=1} });
        mod.ApplyAction(new GameAction { ActionType = "CallScore", ActorSeat = (bidder+1)%3,
            Payload = new Dictionary<string,object>{["Score"]=2} });
        mod.ApplyAction(new GameAction { ActionType = "CallScore", ActorSeat = (bidder+2)%3,
            Payload = new Dictionary<string,object>{["Score"]=1} });

        if (state.LandlordSeat == -1)
            return TestResult.Fail("Landlord not assigned after all bid");
        if (state.Hands[state.LandlordSeat].Count != 20)
            return TestResult.Fail($"Landlord should have 20 cards, got {state.Hands[state.LandlordSeat].Count}");
        return TestResult.Ok();
    }

    private static TestResult Test_WinEmptiesHand()
    {
        var mod = new DouDizhuModule();
        mod.Init(DifficultyLevel.Easy);
        mod.StartMatch(seed: 7);
        var state = mod.InternalState;

        // Fast-bid seat 0 as landlord
        int bs = state.BidStartSeat;
        mod.ApplyAction(new GameAction { ActionType="CallScore", ActorSeat=bs,
            Payload=new Dictionary<string,object>{["Score"]=3}});

        // Manually empty landlord's hand and play last card
        int ls = state.LandlordSeat;
        state.Hands[ls].RemoveRange(1, state.Hands[ls].Count - 1);
        state.ActiveSeat = ls;
        state.TableCards = new List<Card>();
        state.TableLeaderSeat = ls;

        var lastCard = new List<Card> { state.Hands[ls][0] };
        bool ok = mod.ApplyAction(new GameAction
        {
            ActionType = "Play", ActorSeat = ls,
            Payload = new Dictionary<string,object>{["Cards"]=lastCard}
        });

        if (!ok) return TestResult.Fail("Last card play rejected");
        if (state.Phase != DouDizhuPhase.Finished)
            return TestResult.Fail($"Phase should be Finished, got {state.Phase}");
        if (state.ResultWinnerSeat != ls)
            return TestResult.Fail("Winner should be landlord seat");
        return TestResult.Ok();
    }

    private static TestResult Test_Reset()
    {
        var mod = new DouDizhuModule();
        mod.Init(DifficultyLevel.Easy);
        mod.StartMatch(seed: 5);
        mod.Reset();
        var state = mod.InternalState;

        if (state.Phase != DouDizhuPhase.Uninitialized)
            return TestResult.Fail($"Phase after reset: {state.Phase}");
        if (state.TurnNumber != 0)
            return TestResult.Fail($"TurnNumber after reset: {state.TurnNumber}");
        foreach (var h in state.Hands)
            if (h.Count != 0)
                return TestResult.Fail("Hand not cleared after reset");
        return TestResult.Ok();
    }
}
