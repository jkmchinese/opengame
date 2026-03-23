using System.Collections.Generic;
using System.Linq;
using OpenGame.Core.Interfaces;
using OpenGame.Core.Models;

namespace OpenGame.GameModules.ShengJi;

public sealed class ShengJiModule : IGameModule
{
    private readonly ShengJiState _state = new();
    public ShengJiState InternalState => _state;
    public GameType GameType => GameType.ShengJi;

    public void Init(DifficultyLevel difficulty)
    {
        _state.Phase      = ShengJiPhase.Init;
        _state.IsFinished = false;
        _state.ResultType = "Ongoing";
        _state.TurnNumber = 0;
    }

    public void StartMatch(int seed)
    {
        var (hands, kitty) = ShengJiDeck.ShuffleAndDeal(seed);
        int levelRank = _state.TeamLevel[_state.ZhuangTeam];
        _state.Trump                = new TrumpContext(levelRank, ShengJiSuit.None);
        _state.Hands                = hands;
        _state.Kitty                = kitty;
        _state.Phase                = ShengJiPhase.TrumpDeclaration;
        _state.ActiveSeat           = 0;
        _state.LeadSeat             = 0;
        _state.TrickNumber          = 0;
        _state.TrickPlayed          = 0;
        _state.CurrentTrick         = new ShengJiPlay?[4];
        _state.TeamPoints           = new[] { 0, 0 };
        _state.DeclaredSuit         = ShengJiSuit.None;
        _state.DeclaredStrength     = 0;
        _state.DeclaredBySeat       = -1;
        _state.DeclarationPassCount = 0;
        _state.IsFinished           = false;
        _state.ResultType           = "Ongoing";
        _state.TurnNumber           = 1;
    }

    public bool ApplyAction(GameAction action)
    {
        if (_state.IsFinished) return false;
        _state.TurnNumber++;
        if (action.ActionType == "Surrender")
        {
            _state.IsFinished = true;
            _state.WinnerTeam = 1 - (_state.ActiveSeat % 2);
            _state.ResultType = "Surrender";
            _state.Phase      = ShengJiPhase.Finished;
            return true;
        }
        return _state.Phase switch
        {
            ShengJiPhase.TrumpDeclaration => HandleDeclaration(action),
            ShengJiPhase.KittyExchange    => HandleKittyExchange(action),
            ShengJiPhase.Playing          => HandlePlay(action),
            _ => false
        };
    }

    private bool HandleDeclaration(GameAction action)
    {
        if (action.ActionType == "PassDeclaration")
        {
            _state.DeclarationPassCount++;
            _state.ActiveSeat = (_state.ActiveSeat + 1) % 4;
            int needed = _state.DeclaredStrength > 0 ? 3 : 4;
            if (_state.DeclarationPassCount >= needed)
                FinalizeTrumpDeclaration();
            return true;
        }
        if (action.ActionType == "DeclareTrump")
        {
            if (!action.Payload.TryGetValue("Suit",     out var suitObj)) return false;
            if (!action.Payload.TryGetValue("Strength", out var strObj))  return false;
            var suit     = (ShengJiSuit)(int)suitObj;
            int strength = (int)strObj;
            if (strength <= _state.DeclaredStrength && _state.DeclaredStrength > 0)
                return false;
            _state.DeclaredSuit     = suit;
            _state.DeclaredStrength = strength;
            _state.DeclaredBySeat   = action.ActorSeat;
            if (strength >= 2)
            {
                FinalizeTrumpDeclaration();
                return true;
            }
            _state.DeclarationPassCount = 0;
            _state.ActiveSeat = (_state.ActiveSeat + 1) % 4;
            return true;
        }
        return false;
    }

    private void FinalizeTrumpDeclaration()
    {
        var finalSuit = _state.DeclaredSuit != ShengJiSuit.None
            ? _state.DeclaredSuit : ShengJiSuit.Spade;
        int zhuang = _state.DeclaredBySeat >= 0 ? _state.DeclaredBySeat : 0;
        int level  = _state.TeamLevel[zhuang % 2];
        _state.ZhuangSeat   = zhuang;
        _state.Trump        = new TrumpContext(level, finalSuit);
        _state.ActiveSeat   = zhuang;
        _state.Phase        = ShengJiPhase.KittyExchange;
    }

    private bool HandleKittyExchange(GameAction action)
    {
        if (action.ActionType != "ExchangeKitty")   return false;
        if (action.ActorSeat  != _state.ZhuangSeat) return false;
        if (!action.Payload.TryGetValue("Cards", out var cardsObj)) return false;
        var discard = (List<ShengJiCard>)cardsObj;
        if (discard.Count != 8) return false;
        var hand = _state.Hands[_state.ZhuangSeat];
        hand.AddRange(_state.Kitty);
        foreach (var c in discard) hand.Remove(c);
        _state.Kitty       = discard;
        _state.LeadSeat    = _state.ZhuangSeat;
        _state.ActiveSeat  = _state.ZhuangSeat;
        _state.Phase       = ShengJiPhase.Playing;
        _state.TrickNumber = 0;
        return true;
    }

    private bool HandlePlay(GameAction action)
    {
        if (action.ActionType != "Play")            return false;
        if (action.ActorSeat  != _state.ActiveSeat) return false;
        if (!action.Payload.TryGetValue("Cards", out var cardsObj)) return false;
        var played = (List<ShengJiCard>)cardsObj;
        var play   = ShengJiPlayClassifier.Classify(played, _state.Trump);
        if (play.Type == ShengJiPlayType.Invalid) return false;
        var hand     = _state.Hands[_state.ActiveSeat];
        bool isLeader = _state.TrickPlayed == 0;
        if (!isLeader)
        {
            var led = _state.CurrentTrick[_state.LeadSeat]!;
            if (played.Count != led.CardCount) return false;
            if (!ShengJiPlayValidator.IsLegalFollow(hand, led, play, _state.Trump))
                return false;
        }
        foreach (var c in played)
            if (!hand.Remove(c)) return false;
        _state.CurrentTrick[_state.ActiveSeat] = play;
        _state.TrickPlayed++;
        if (_state.TrickPlayed == 4)
        {
            int winner = ShengJiPlayValidator.GetTrickWinner(
                _state.CurrentTrick!, _state.LeadSeat, _state.Trump);
            int pts = _state.CurrentTrick
                .Where(p => p != null)
                .Sum(p => ShengJiPlayValidator.CountPoints(p!.Cards));
            _state.TeamPoints[winner % 2] += pts;
            _state.TrickNumber++;
            _state.LeadSeat     = winner;
            _state.ActiveSeat   = winner;
            _state.TrickPlayed  = 0;
            _state.CurrentTrick = new ShengJiPlay?[4];
            if (_state.TrickNumber == 25)
                FinalizeScoring();
        }
        else
        {
            _state.ActiveSeat = (_state.ActiveSeat + 1) % 4;
        }
        return true;
    }

    private void FinalizeScoring()
    {
        int attackTeam = 1 - _state.ZhuangTeam;
        int kittyPts   = ShengJiPlayValidator.CountPoints(_state.Kitty);
        if (_state.LeadSeat % 2 == attackTeam)
            _state.TeamPoints[attackTeam] += kittyPts * 2;
        else
            _state.TeamPoints[_state.ZhuangTeam] += kittyPts * 2;
        bool attackWins   = _state.TeamPoints[attackTeam] >= 80;
        _state.WinnerTeam = attackWins ? attackTeam : _state.ZhuangTeam;
        _state.ResultType = attackWins ? "AttackWon" : "ZhuangWon";
        _state.IsFinished = true;
        _state.Phase      = ShengJiPhase.Finished;
    }

    public GameSnapshot GetState()
    {
        var data = new Dictionary<string, object>
        {
            ["Phase"]       = _state.Phase.ToString(),
            ["ActiveSeat"]  = _state.ActiveSeat,
            ["TrickNumber"] = _state.TrickNumber,
            ["ZhuangSeat"]  = _state.ZhuangSeat,
            ["TrumpSuit"]   = _state.Trump.TrumpSuit.ToString(),
            ["LevelRank"]   = _state.Trump.LevelRank,
            ["TeamPoints0"] = _state.TeamPoints[0],
            ["TeamPoints1"] = _state.TeamPoints[1],
            ["IsFinished"]  = _state.IsFinished,
            ["ResultType"]  = _state.ResultType
        };
        return new GameSnapshot
        {
            GameType   = GameType.ShengJi,
            TurnNumber = _state.TurnNumber,
            ActiveSeat = _state.ActiveSeat,
            Phase      = _state.Phase.ToString(),
            Data       = data
        };
    }

    public GameResult JudgeResult() => new()
    {
        IsFinished = _state.IsFinished,
        WinnerSeat = _state.WinnerTeam * 2,
        SeatScores = new Dictionary<int, int>
        {
            [0] = _state.TeamPoints[0], [1] = _state.TeamPoints[1],
            [2] = _state.TeamPoints[0], [3] = _state.TeamPoints[1]
        },
        ResultType = _state.ResultType
    };

    public void Reset() => Init(DifficultyLevel.Easy);
}
