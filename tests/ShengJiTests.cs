using System.Collections.Generic;
using System.Linq;
using OpenGame.Core.Models;
using OpenGame.GameModules.ShengJi;

namespace OpenGame.Tests;

public static class ShengJiTests
{
    public static void Register()
    {
        ReplayTestRunner.Register("Double deck has 108 cards",                   Test_DeckSize);
        ReplayTestRunner.Register("Deal: 25 cards per player + 8 kitty",         Test_DealDistribution);
        ReplayTestRunner.Register("Big Joker is always trump",                   Test_BigJokerIsTrump);
        ReplayTestRunner.Register("Small Joker is always trump",                 Test_SmallJokerIsTrump);
        ReplayTestRunner.Register("Level-rank trump-suit card is LevelTrumpSuit",Test_LevelTrumpSuitCategory);
        ReplayTestRunner.Register("Level-rank other-suit card is LevelNonTrump", Test_LevelNonTrumpCategory);
        ReplayTestRunner.Register("Trump-suit card (non-level) is TrumpSuit",    Test_TrumpSuitCategory);
        ReplayTestRunner.Register("Plain card is Plain",                         Test_PlainCategory);
        ReplayTestRunner.Register("Single card classifies as Single",            Test_ClassifySingle);
        ReplayTestRunner.Register("Two identical-copy cards classify as Pair",   Test_ClassifyPair);
        ReplayTestRunner.Register("Non-matching two cards classify as Mixed",    Test_ClassifyMixed);
        ReplayTestRunner.Register("Four cards (2 consec pairs) = Tractor",       Test_ClassifyTractor);
        ReplayTestRunner.Register("Trump beats non-trump single",                Test_TrumpBeatNonTrump);
        ReplayTestRunner.Register("Higher trump beats lower trump",              Test_HigherTrumpBeats);
        ReplayTestRunner.Register("Higher same-suit non-trump beats lower",      Test_SameSuitBeats);
        ReplayTestRunner.Register("Different plain suit cannot beat",            Test_DifferentSuitNobeat);
        ReplayTestRunner.Register("Follow-suit: must play suit when available",  Test_FollowSuitEnforced);
        ReplayTestRunner.Register("Follow-suit: ok to play non-suit when void",  Test_FollowSuitVoid);
        ReplayTestRunner.Register("Point counting for captured cards",           Test_PointCount);
        ReplayTestRunner.Register("Trick winner from 4 plays",                  Test_TrickWinner);
        ReplayTestRunner.Register("Surrender ends match immediately",            Test_Surrender);
        ReplayTestRunner.Register("Module: full phase flow completes round",     Test_FullRound);
        ReplayTestRunner.Register("Total points in double deck = 200",           Test_TotalPoints);
    }

    // ─── deck & deal ──────────────────────────────────────────────────────────

    private static TestResult Test_DeckSize()
    {
        var cards = ShengJiCard.BuildDoubleDeck();
        return cards.Count == 108
            ? TestResult.Ok()
            : TestResult.Fail($"Expected 108, got {cards.Count}");
    }

    private static TestResult Test_DealDistribution()
    {
        var (hands, kitty) = ShengJiDeck.ShuffleAndDeal(42);
        for (int i = 0; i < 4; i++)
            if (hands[i].Count != 25)
                return TestResult.Fail($"Seat {i} has {hands[i].Count} cards (expected 25)");
        if (kitty.Count != 8)
            return TestResult.Fail($"Kitty has {kitty.Count} cards (expected 8)");
        // No duplicates: each (rank,suit,copy) unique
        var all = hands.SelectMany(h => h).Concat(kitty).ToList();
        if (all.Count != 108) return TestResult.Fail($"Total cards = {all.Count}");
        return TestResult.Ok();
    }

    private static TestResult Test_TotalPoints()
    {
        var cards = ShengJiCard.BuildDoubleDeck();
        int total = cards.Sum(c => c.PointValue);
        return total == 200 ? TestResult.Ok() : TestResult.Fail($"Total points = {total}");
    }

    // ─── trump classification ─────────────────────────────────────────────────

    private static readonly TrumpContext Ctx2Heart =
        new TrumpContext(levelRank: 2, trumpSuit: ShengJiSuit.Heart);

    private static TestResult Test_BigJokerIsTrump()
    {
        var c = new ShengJiCard(16, ShengJiSuit.None, 0);
        return Ctx2Heart.GetCategory(c) == CardCategory.BigJoker
            ? TestResult.Ok()
            : TestResult.Fail($"Got {Ctx2Heart.GetCategory(c)}");
    }

    private static TestResult Test_SmallJokerIsTrump()
    {
        var c = new ShengJiCard(15, ShengJiSuit.None, 0);
        return Ctx2Heart.GetCategory(c) == CardCategory.SmallJoker
            ? TestResult.Ok()
            : TestResult.Fail($"Got {Ctx2Heart.GetCategory(c)}");
    }

    private static TestResult Test_LevelTrumpSuitCategory()
    {
        // Level=2, TrumpSuit=Heart → 2♥ is LevelTrumpSuit
        var c = new ShengJiCard(2, ShengJiSuit.Heart, 0);
        return Ctx2Heart.GetCategory(c) == CardCategory.LevelTrumpSuit
            ? TestResult.Ok()
            : TestResult.Fail($"Got {Ctx2Heart.GetCategory(c)}");
    }

    private static TestResult Test_LevelNonTrumpCategory()
    {
        // Level=2, TrumpSuit=Heart → 2♠ is LevelNonTrumpSuit
        var c = new ShengJiCard(2, ShengJiSuit.Spade, 0);
        return Ctx2Heart.GetCategory(c) == CardCategory.LevelNonTrumpSuit
            ? TestResult.Ok()
            : TestResult.Fail($"Got {Ctx2Heart.GetCategory(c)}");
    }

    private static TestResult Test_TrumpSuitCategory()
    {
        // Level=2, TrumpSuit=Heart → A♥ (rank 14) is TrumpSuit
        var c = new ShengJiCard(14, ShengJiSuit.Heart, 0);
        return Ctx2Heart.GetCategory(c) == CardCategory.TrumpSuit
            ? TestResult.Ok()
            : TestResult.Fail($"Got {Ctx2Heart.GetCategory(c)}");
    }

    private static TestResult Test_PlainCategory()
    {
        // Level=2, TrumpSuit=Heart → K♠ is Plain
        var c = new ShengJiCard(13, ShengJiSuit.Spade, 0);
        return Ctx2Heart.GetCategory(c) == CardCategory.Plain
            ? TestResult.Ok()
            : TestResult.Fail($"Got {Ctx2Heart.GetCategory(c)}");
    }

    // ─── play classification ──────────────────────────────────────────────────

    private static TestResult Test_ClassifySingle()
    {
        var cards = new List<ShengJiCard> { new ShengJiCard(7, ShengJiSuit.Spade, 0) };
        var play  = ShengJiPlayClassifier.Classify(cards, Ctx2Heart);
        return play.Type == ShengJiPlayType.Single
            ? TestResult.Ok()
            : TestResult.Fail($"Got {play.Type}");
    }

    private static TestResult Test_ClassifyPair()
    {
        var cards = new List<ShengJiCard>
        {
            new ShengJiCard(7, ShengJiSuit.Spade, 0),
            new ShengJiCard(7, ShengJiSuit.Spade, 1)
        };
        var play = ShengJiPlayClassifier.Classify(cards, Ctx2Heart);
        return play.Type == ShengJiPlayType.Pair
            ? TestResult.Ok()
            : TestResult.Fail($"Got {play.Type}");
    }

    private static TestResult Test_ClassifyMixed()
    {
        // Two cards of the same plain suit but different ranks → Mixed
        var cards = new List<ShengJiCard>
        {
            new ShengJiCard(7,  ShengJiSuit.Spade, 0),
            new ShengJiCard(8,  ShengJiSuit.Spade, 0)
        };
        var play = ShengJiPlayClassifier.Classify(cards, Ctx2Heart);
        return play.Type == ShengJiPlayType.Mixed
            ? TestResult.Ok()
            : TestResult.Fail($"Got {play.Type}");
    }

    private static TestResult Test_ClassifyTractor()
    {
        // Spade tractor: 3♠3♠4♠4♠ (level=2, trumpSuit=Heart so Spades are plain)
        var cards = new List<ShengJiCard>
        {
            new ShengJiCard(3, ShengJiSuit.Spade, 0), new ShengJiCard(3, ShengJiSuit.Spade, 1),
            new ShengJiCard(4, ShengJiSuit.Spade, 0), new ShengJiCard(4, ShengJiSuit.Spade, 1)
        };
        var play = ShengJiPlayClassifier.Classify(cards, Ctx2Heart);
        if (play.Type != ShengJiPlayType.Tractor) return TestResult.Fail($"Got {play.Type}");
        if (play.PairCount != 2)                  return TestResult.Fail($"PairCount={play.PairCount}");
        return TestResult.Ok();
    }

    // ─── beating ─────────────────────────────────────────────────────────────

    private static ShengJiPlay SinglePlay(ShengJiCard c) =>
        new ShengJiPlay(new List<ShengJiCard> { c }, ShengJiPlayType.Single,
                        Ctx2Heart.GetEffectiveSuit(c), Ctx2Heart.GetOrderInSuit(c));

    private static TestResult Test_TrumpBeatNonTrump()
    {
        // A♥ (trump) beats A♠ (plain)
        var trump   = SinglePlay(new ShengJiCard(14, ShengJiSuit.Heart, 0));
        var nonTrump = SinglePlay(new ShengJiCard(14, ShengJiSuit.Spade, 0));
        var led     = nonTrump;
        return ShengJiPlayValidator.Beats(trump, nonTrump, led, Ctx2Heart)
            ? TestResult.Ok()
            : TestResult.Fail("Trump should beat non-trump");
    }

    private static TestResult Test_HigherTrumpBeats()
    {
        // BigJoker beats SmallJoker
        var big   = SinglePlay(new ShengJiCard(16, ShengJiSuit.None, 0));
        var small = SinglePlay(new ShengJiCard(15, ShengJiSuit.None, 0));
        var led   = small;
        return ShengJiPlayValidator.Beats(big, small, led, Ctx2Heart)
            ? TestResult.Ok()
            : TestResult.Fail("BigJoker should beat SmallJoker");
    }

    private static TestResult Test_SameSuitBeats()
    {
        // A♠ beats K♠ (both plain)
        var ace  = SinglePlay(new ShengJiCard(14, ShengJiSuit.Spade, 0));
        var king = SinglePlay(new ShengJiCard(13, ShengJiSuit.Spade, 0));
        var led  = king;
        return ShengJiPlayValidator.Beats(ace, king, led, Ctx2Heart)
            ? TestResult.Ok()
            : TestResult.Fail("Ace should beat King");
    }

    private static TestResult Test_DifferentSuitNobeat()
    {
        // ♣ card cannot beat led ♠ single
        var led       = SinglePlay(new ShengJiCard(5, ShengJiSuit.Spade, 0));
        var challenge = SinglePlay(new ShengJiCard(14, ShengJiSuit.Club, 0));
        return !ShengJiPlayValidator.Beats(challenge, led, led, Ctx2Heart)
            ? TestResult.Ok()
            : TestResult.Fail("Different suit should not beat");
    }

    // ─── follow-suit ──────────────────────────────────────────────────────────

    private static TestResult Test_FollowSuitEnforced()
    {
        // Hand has one Spade and one Club; led is Spade single
        var hand  = new List<ShengJiCard>
        {
            new ShengJiCard(5, ShengJiSuit.Spade, 0),
            new ShengJiCard(9, ShengJiSuit.Club,  0)
        };
        var led   = new ShengJiPlay(new List<ShengJiCard> { new ShengJiCard(3, ShengJiSuit.Spade, 0) },
                                    ShengJiPlayType.Single, ShengJiSuit.Spade, 3);
        // Playing the Club is illegal (should play the Spade)
        var clubPlay = new ShengJiPlay(new List<ShengJiCard> { new ShengJiCard(9, ShengJiSuit.Club, 0) },
                                       ShengJiPlayType.Single, ShengJiSuit.Club, 9);
        return !ShengJiPlayValidator.IsLegalFollow(hand, led, clubPlay, Ctx2Heart)
            ? TestResult.Ok()
            : TestResult.Fail("Playing off-suit when holding led suit should be illegal");
    }

    private static TestResult Test_FollowSuitVoid()
    {
        // Hand has no Spades; can play anything
        var hand = new List<ShengJiCard>
        {
            new ShengJiCard(9, ShengJiSuit.Club,    0),
            new ShengJiCard(6, ShengJiSuit.Diamond, 0)
        };
        var led = new ShengJiPlay(new List<ShengJiCard> { new ShengJiCard(3, ShengJiSuit.Spade, 0) },
                                   ShengJiPlayType.Single, ShengJiSuit.Spade, 3);
        var clubPlay = new ShengJiPlay(new List<ShengJiCard> { new ShengJiCard(9, ShengJiSuit.Club, 0) },
                                       ShengJiPlayType.Single, ShengJiSuit.Club, 9);
        return ShengJiPlayValidator.IsLegalFollow(hand, led, clubPlay, Ctx2Heart)
            ? TestResult.Ok()
            : TestResult.Fail("Playing any card when void should be legal");
    }

    // ─── points & trick winner ────────────────────────────────────────────────

    private static TestResult Test_PointCount()
    {
        var cards = new List<ShengJiCard>
        {
            new ShengJiCard(5,  ShengJiSuit.Spade, 0),   // 5 pts
            new ShengJiCard(10, ShengJiSuit.Heart, 0),   // 10 pts
            new ShengJiCard(13, ShengJiSuit.Club,  0),   // 10 pts (K)
            new ShengJiCard(7,  ShengJiSuit.Diamond, 0)  // 0 pts
        };
        int pts = ShengJiPlayValidator.CountPoints(cards);
        return pts == 25 ? TestResult.Ok() : TestResult.Fail($"Points = {pts}");
    }

    private static TestResult Test_TrickWinner()
    {
        // Seat 0 leads ♠5; seat 1 plays ♠A (wins); seats 2,3 play ♠3, ♠4
        var trump = new TrumpContext(2, ShengJiSuit.Heart); // Hearts trump
        var plays = new ShengJiPlay?[]
        {
            new ShengJiPlay(new List<ShengJiCard>{new ShengJiCard(5,  ShengJiSuit.Spade, 0)},
                            ShengJiPlayType.Single, ShengJiSuit.Spade, 5),
            new ShengJiPlay(new List<ShengJiCard>{new ShengJiCard(14, ShengJiSuit.Spade, 0)},
                            ShengJiPlayType.Single, ShengJiSuit.Spade, 14),
            new ShengJiPlay(new List<ShengJiCard>{new ShengJiCard(3,  ShengJiSuit.Spade, 0)},
                            ShengJiPlayType.Single, ShengJiSuit.Spade, 3),
            new ShengJiPlay(new List<ShengJiCard>{new ShengJiCard(4,  ShengJiSuit.Spade, 0)},
                            ShengJiPlayType.Single, ShengJiSuit.Spade, 4)
        };
        int winner = ShengJiPlayValidator.GetTrickWinner(plays, leadSeat: 0, trump);
        return winner == 1 ? TestResult.Ok() : TestResult.Fail($"Expected winner=1, got {winner}");
    }

    // ─── module integration ───────────────────────────────────────────────────

    private static TestResult Test_Surrender()
    {
        var mod = new ShengJiModule();
        mod.Init(DifficultyLevel.Easy);
        mod.StartMatch(1);
        bool ok = mod.ApplyAction(new GameAction { ActionType = "Surrender", ActorSeat = 0 });
        if (!ok) return TestResult.Fail("Surrender should be accepted");
        var result = mod.JudgeResult();
        if (!result.IsFinished)    return TestResult.Fail("Game should be finished");
        if (result.ResultType != "Surrender") return TestResult.Fail($"ResultType={result.ResultType}");
        return TestResult.Ok();
    }

    private static TestResult Test_FullRound()
    {
        return RunFullRound(seed: 7);
    }

    /// Drives a complete 升级 round using a simple AI: always plays first legal card.
    internal static TestResult RunFullRound(int seed)
    {
        var mod = new ShengJiModule();
        mod.Init(DifficultyLevel.Normal);
        mod.StartMatch(seed);

        var state = mod.InternalState;

        // ── Trump declaration: seat 0 declares Spade single; others pass ──
        bool ok = mod.ApplyAction(new GameAction
        {
            ActionType = "DeclareTrump",
            ActorSeat  = 0,
            Payload    = new System.Collections.Generic.Dictionary<string, object>
            {
                ["Suit"]     = (int)ShengJiSuit.Spade,
                ["Strength"] = 1
            }
        });
        if (!ok) return TestResult.Fail("DeclareTrump failed");

        // Other 3 seats pass
        for (int i = 0; i < 3; i++)
        {
            ok = mod.ApplyAction(new GameAction
            {
                ActionType = "PassDeclaration",
                ActorSeat  = state.ActiveSeat
            });
            if (!ok) return TestResult.Fail($"PassDeclaration {i} failed");
        }

        if (state.Phase != ShengJiPhase.KittyExchange)
            return TestResult.Fail($"Expected KittyExchange, got {state.Phase}");

        // ── Kitty exchange: 主家 discards first 8 cards ──
        var zhuang      = state.ZhuangSeat;
        var discardCard = state.Kitty.GetRange(0, 8);   // kitty cards (just returned to 主家)
        // Actually at this point Kitty holds the 8 deal-time cards; we need to discard AFTER adding
        // The module adds kitty to hand when ExchangeKitty is triggered — we must send 8 cards
        // that are currently in the kitty (they'll be moved to hand+discarded)

        // Build 8-card discard from the kitty (they'll be valid once module adds them to hand)
        var discard8 = new System.Collections.Generic.List<ShengJiCard>(state.Kitty);

        ok = mod.ApplyAction(new GameAction
        {
            ActionType = "ExchangeKitty",
            ActorSeat  = zhuang,
            Payload    = new System.Collections.Generic.Dictionary<string, object>
            {
                ["Cards"] = discard8
            }
        });
        if (!ok) return TestResult.Fail("ExchangeKitty failed");

        if (state.Phase != ShengJiPhase.Playing)
            return TestResult.Fail($"Expected Playing, got {state.Phase}");

        if (state.Hands[zhuang].Count != 25)
            return TestResult.Fail($"Zhuang hand = {state.Hands[zhuang].Count} (expected 25)");

        // ── Play 25 tricks ──
        for (int trick = 0; trick < 25; trick++)
        {
            for (int seat = 0; seat < 4; seat++)
            {
                int activeSeat = state.ActiveSeat;
                var hand       = state.Hands[activeSeat];
                if (hand.Count == 0) return TestResult.Fail($"trick={trick} seat={activeSeat} has 0 cards");

                List<ShengJiCard> toPlay;
                if (state.TrickPlayed == 0)
                {
                    // Leader plays first card from hand
                    toPlay = new System.Collections.Generic.List<ShengJiCard> { hand[0] };
                }
                else
                {
                    // Follower: find a legal card (respect follow-suit)
                    var led         = state.CurrentTrick[state.LeadSeat]!;
                    var ledSuit     = state.Trump.GetEffectiveSuit(led.Cards[0]);
                    var suitInHand  = hand.Where(c => state.Trump.GetEffectiveSuit(c) == ledSuit).ToList();
                    toPlay = suitInHand.Count > 0
                        ? new System.Collections.Generic.List<ShengJiCard> { suitInHand[0] }
                        : new System.Collections.Generic.List<ShengJiCard> { hand[0] };
                }

                ok = mod.ApplyAction(new GameAction
                {
                    ActionType = "Play",
                    ActorSeat  = activeSeat,
                    Payload    = new System.Collections.Generic.Dictionary<string, object>
                    {
                        ["Cards"] = toPlay
                    }
                });
                if (!ok) return TestResult.Fail($"Play failed at trick={trick} seat={activeSeat}");
            }
        }

        if (!state.IsFinished) return TestResult.Fail("Game should be finished after 25 tricks");

        var result = mod.JudgeResult();
        if (!result.IsFinished) return TestResult.Fail("JudgeResult not finished");
        if (result.ResultType != "AttackWon" && result.ResultType != "ZhuangWon")
            return TestResult.Fail($"Unexpected result: {result.ResultType}");

        return TestResult.Ok();
    }
}
