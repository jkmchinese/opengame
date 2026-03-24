using System.Collections.Generic;
using System.Linq;
using OpenGame.Core.Interfaces;
using OpenGame.Core.Models;

namespace OpenGame.GameModules.DouDizhu;

public sealed class DouDizhuModule : IGameModule
{
    private readonly DouDizhuState _state = new();
    private DifficultyLevel _difficulty = DifficultyLevel.Easy;

    public GameType GameType => GameType.DouDizhu;

    // ───────── lifecycle ─────────────────────────────────────────────────────

    public void Init(DifficultyLevel difficulty)
    {
        _difficulty = difficulty;
        _state.Phase = DouDizhuPhase.Uninitialized;
        _state.TurnNumber = 0;
    }

    public void StartMatch(int seed)
    {
        var (h0, h1, h2, hole) = Deck.ShuffleAndDeal(seed);
        _state.Hands[0] = SortHand(h0);
        _state.Hands[1] = SortHand(h1);
        _state.Hands[2] = SortHand(h2);
        _state.HoleCards.Clear();
        _state.HoleCards.AddRange(hole);

        _state.BidStartSeat = seed % 3;
        _state.ActiveSeat = _state.BidStartSeat;
        _state.BidRound = 0;
        _state.HighestBid = 0;
        for (int i = 0; i < 3; i++) _state.BidScores[i] = 0;

        _state.LandlordSeat = -1;
        _state.TableCards = new();
        _state.TableLeaderSeat = 0;
        _state.ConsecutivePasses = 0;
        _state.BombCount = 0;
        _state.BaseMultiplier = 1;
        _state.TurnNumber = 1;
        _state.Phase = DouDizhuPhase.Bidding;
    }

    // ───────── actions ────────────────────────────────────────────────────────

    public bool ApplyAction(GameAction action)
    {
        bool accepted = action.ActionType switch
        {
            "CallScore" => HandleCallScore(action),
            "Play"      => HandlePlay(action),
            "Pass"      => HandlePass(),
            _ => false
        };
        if (accepted) _state.TurnNumber++;
        return accepted;
    }

    // ───────── bidding phase ─────────────────────────────────────────────────

    private bool HandleCallScore(GameAction action)
    {
        if (_state.Phase != DouDizhuPhase.Bidding) return false;
        if (action.ActorSeat != _state.ActiveSeat) return false;

        int score = action.Payload.TryGetValue("Score", out var sv) ? (int)sv : 0;

        if (score < 0 || score > 3) return false;
        if (score <= _state.HighestBid) score = 0; // treated as pass-bid

        _state.BidScores[_state.ActiveSeat] = score;
        if (score > _state.HighestBid) _state.HighestBid = score;

        _state.BidRound++;
        bool immediateWin = score == 3;
        bool allBid = _state.BidRound >= 3;

        if (immediateWin || allBid)
        {
            int winner = DetermineLandlord();
            if (winner == -1)
            {
                // No one bid – restart (in real game re-deal, here we just re-enter bidding)
                StartMatch(_state.TurnNumber);
                return true;
            }
            AssignLandlord(winner);
        }
        else
        {
            _state.ActiveSeat = (_state.ActiveSeat + 1) % 3;
        }

        return true;
    }

    private int DetermineLandlord()
    {
        int best = -1, bestScore = 0;
        for (int i = 0; i < 3; i++)
            if (_state.BidScores[i] > bestScore) { bestScore = _state.BidScores[i]; best = i; }
        return best;
    }

    private void AssignLandlord(int seat)
    {
        _state.LandlordSeat = seat;
        _state.Hands[seat].AddRange(_state.HoleCards);
        _state.Hands[seat] = SortHand(_state.Hands[seat]);
        _state.BaseMultiplier = _state.HighestBid;
        _state.TableLeaderSeat = seat;
        _state.ActiveSeat = seat;
        _state.Phase = DouDizhuPhase.Playing;
    }

    // ───────── playing phase ─────────────────────────────────────────────────

    private bool HandlePlay(GameAction action)
    {
        if (_state.Phase != DouDizhuPhase.Playing) return false;
        if (action.ActorSeat != _state.ActiveSeat) return false;

        var cards = ParseCards(action);
        if (cards.Count == 0) return false;

        // Validate cards are in hand
        if (!CardsInHand(_state.ActiveSeat, cards)) return false;

        // Validate beat
        if (!PlayValidator.CanBeat(_state.TableCards, cards,
                                   _state.TableLeaderSeat, _state.ActiveSeat))
            return false;

        // Apply
        RemoveFromHand(_state.ActiveSeat, cards);
        _state.TableCards = new List<Card>(cards);
        _state.TableLeaderSeat = _state.ActiveSeat;
        _state.ConsecutivePasses = 0;

        var (type, _) = HandClassifier.Classify(cards);
        if (type is HandType.Bomb or HandType.RocketBomb)
            _state.BombCount++;

        // Check win
        if (_state.Hands[_state.ActiveSeat].Count == 0)
        {
            _state.ResultWinnerSeat = _state.ActiveSeat;
            _state.Phase = DouDizhuPhase.Finished;
            return true;
        }

        _state.ActiveSeat = (_state.ActiveSeat + 1) % 3;
        return true;
    }

    private bool HandlePass()
    {
        if (_state.Phase != DouDizhuPhase.Playing) return false;
        if (_state.ActiveSeat == _state.TableLeaderSeat) return false; // leader cannot pass

        _state.ConsecutivePasses++;
        int remaining = 2 - _state.ConsecutivePasses;
        if (remaining <= 0)
        {
            // All others passed – leader starts new trick
            _state.TableCards = new();
            _state.ConsecutivePasses = 0;
            _state.ActiveSeat = _state.TableLeaderSeat;
        }
        else
        {
            _state.ActiveSeat = (_state.ActiveSeat + 1) % 3;
        }
        return true;
    }

    // ───────── query ─────────────────────────────────────────────────────────

    public GameSnapshot GetState()
    {
        var data = new Dictionary<string, object>
        {
            ["Phase"]        = _state.Phase.ToString(),
            ["LandlordSeat"] = _state.LandlordSeat,
            ["HandCounts"]   = new[] { _state.Hands[0].Count, _state.Hands[1].Count, _state.Hands[2].Count },
            ["TableCount"]   = _state.TableCards.Count,
            ["TableLeader"]  = _state.TableLeaderSeat,
            ["BombCount"]    = _state.BombCount,
            ["Multiplier"]   = _state.BaseMultiplier * (1 << _state.BombCount)
        };
        return new GameSnapshot
        {
            GameType   = GameType.DouDizhu,
            TurnNumber = _state.TurnNumber,
            ActiveSeat = _state.ActiveSeat,
            Phase      = _state.Phase.ToString(),
            Data       = data
        };
    }

    public GameResult JudgeResult()
    {
        if (_state.Phase != DouDizhuPhase.Finished)
            return new GameResult { IsFinished = false, ResultType = "Ongoing" };

        int multiplier = _state.BaseMultiplier * (1 << _state.BombCount);
        bool landlordWon = _state.ResultWinnerSeat == _state.LandlordSeat;
        int value = multiplier;

        var scores = new Dictionary<int, int>();
        for (int i = 0; i < 3; i++)
        {
            if (i == _state.LandlordSeat)
                scores[i] = landlordWon ? value * 2 : -value * 2;
            else
                scores[i] = landlordWon ? -value : value;
        }

        return new GameResult
        {
            IsFinished = true,
            WinnerSeat = _state.ResultWinnerSeat,
            ResultType = landlordWon ? "LandlordWon" : "FarmerWon",
            SeatScores = scores
        };
    }

    public void Reset()
    {
        _state.Phase = DouDizhuPhase.Uninitialized;
        foreach (var h in _state.Hands) h.Clear();
        _state.HoleCards.Clear();
        _state.TableCards.Clear();
        _state.TurnNumber = 0;
        _state.LandlordSeat = -1;
        _state.ResultWinnerSeat = -1;
    }

    // UI helpers for local play prototyping.
    public IReadOnlyList<Card> GetSeatHand(int seat)
    {
        if (seat < 0 || seat > 2) return new List<Card>();
        return new List<Card>(_state.Hands[seat]);
    }

    public IReadOnlyList<Card> GetTableCards() => new List<Card>(_state.TableCards);

    public int GetTableLeaderSeat() => _state.TableLeaderSeat;

    // ───────── helpers ────────────────────────────────────────────────────────

    private static List<Card> SortHand(List<Card> hand) =>
        hand.OrderByDescending(c => c.Rank).ThenBy(c => c.Suit).ToList();

    private static List<Card> ParseCards(GameAction action)
    {
        if (!action.Payload.TryGetValue("Cards", out var raw)) return new();
        if (raw is List<Card> cards) return cards;
        return new();
    }

    private bool CardsInHand(int seat, List<Card> played)
    {
        var hand = new List<Card>(_state.Hands[seat]);
        foreach (var c in played)
        {
            int idx = hand.FindIndex(h => h.Equals(c));
            if (idx == -1) return false;
            hand.RemoveAt(idx);
        }
        return true;
    }

    private void RemoveFromHand(int seat, List<Card> played)
    {
        foreach (var c in played)
        {
            int idx = _state.Hands[seat].FindIndex(h => h.Equals(c));
            if (idx >= 0) _state.Hands[seat].RemoveAt(idx);
        }
    }

    /// <summary>Expose internal state for AI and tests.</summary>
    public DouDizhuState InternalState => _state;
}
