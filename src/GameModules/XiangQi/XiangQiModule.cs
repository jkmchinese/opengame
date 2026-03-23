using System.Collections.Generic;
using OpenGame.Core.Interfaces;
using OpenGame.Core.Models;

namespace OpenGame.GameModules.XiangQi;

public sealed class XiangQiModule : IGameModule
{
    private readonly XiangQiState _state = new();

    public GameType GameType => GameType.XiangQi;

    // ─── lifecycle ────────────────────────────────────────────────────────────

    public void Init(DifficultyLevel difficulty)
    {
        _state.Board        = Board.Initial();
        _state.ActiveColor  = PieceColor.Red;
        _state.TurnNumber   = 0;
        _state.IsFinished   = false;
        _state.WinnerColor  = null;
        _state.ResultType   = "Ongoing";
        _state.LastMove     = null;
    }

    public void StartMatch(int seed)
    {
        _state.Board        = Board.Initial();
        _state.ActiveColor  = PieceColor.Red;
        _state.TurnNumber   = 1;
        _state.IsFinished   = false;
        _state.WinnerColor  = null;
        _state.ResultType   = "Ongoing";
        _state.LastMove     = null;
    }

    // ─── actions ──────────────────────────────────────────────────────────────

    public bool ApplyAction(GameAction action)
    {
        if (_state.IsFinished) return false;

        if (action.ActionType == "Surrender")
        {
            _state.IsFinished  = true;
            _state.WinnerColor = _state.ActiveColor == PieceColor.Red
                                 ? PieceColor.Black : PieceColor.Red;
            _state.ResultType  = "Surrender";
            _state.TurnNumber++;
            return true;
        }

        if (action.ActionType == "Move")
            return HandleMove(action);

        return false;
    }

    private bool HandleMove(GameAction action)
    {
        if (!action.Payload.TryGetValue("FromCol", out var fcObj) ||
            !action.Payload.TryGetValue("FromRow", out var frObj) ||
            !action.Payload.TryGetValue("ToCol",   out var tcObj) ||
            !action.Payload.TryGetValue("ToRow",   out var trObj))
            return false;

        int fc = (int)fcObj, fr = (int)frObj, tc = (int)tcObj, tr = (int)trObj;
        var move = new XiangQiMove(fc, fr, tc, tr);

        // Piece must exist and belong to the active player
        var piece = _state.Board.Get(fc, fr);
        if (piece is null || piece.Value.Color != _state.ActiveColor) return false;

        // Must be in the legal move list
        var legal = MoveGenerator.GetLegalMoves(_state.Board, _state.ActiveColor);
        bool found = false;
        foreach (var m in legal)
            if (m.FromCol == move.FromCol && m.FromRow == move.FromRow &&
                m.ToCol   == move.ToCol   && m.ToRow   == move.ToRow) { found = true; break; }
        if (!found) return false;

        _state.Board     = _state.Board.ApplyMove(move);
        _state.LastMove  = move;
        _state.TurnNumber++;

        // Switch active player
        var opponent = _state.ActiveColor == PieceColor.Red ? PieceColor.Black : PieceColor.Red;

        if (CheckDetector.IsCheckmate(_state.Board, opponent))
        {
            _state.IsFinished  = true;
            _state.WinnerColor = _state.ActiveColor;
            _state.ResultType  = "Checkmate";
        }
        else if (CheckDetector.IsStalemate(_state.Board, opponent))
        {
            _state.IsFinished  = true;
            _state.WinnerColor = null; // draw / stalemate
            _state.ResultType  = "Stalemate";
        }

        _state.ActiveColor = opponent;
        return true;
    }

    // ─── query ────────────────────────────────────────────────────────────────

    public GameSnapshot GetState()
    {
        bool inCheck = !_state.IsFinished &&
                       CheckDetector.IsInCheck(_state.Board, _state.ActiveColor);
        var data = new Dictionary<string, object>
        {
            ["ActiveColor"] = _state.ActiveColor.ToString(),
            ["InCheck"]     = inCheck,
            ["IsFinished"]  = _state.IsFinished,
            ["ResultType"]  = _state.ResultType,
            ["RedCount"]    = _state.Board.CountPieces(PieceColor.Red),
            ["BlackCount"]  = _state.Board.CountPieces(PieceColor.Black)
        };
        return new GameSnapshot
        {
            GameType   = GameType.XiangQi,
            TurnNumber = _state.TurnNumber,
            ActiveSeat = _state.ActiveColor == PieceColor.Red ? 0 : 1,
            Phase      = _state.ResultType,
            Data       = data
        };
    }

    public GameResult JudgeResult()
    {
        if (!_state.IsFinished)
            return new GameResult { IsFinished = false, ResultType = "Ongoing" };

        int? winnerSeat = _state.WinnerColor.HasValue
            ? (_state.WinnerColor.Value == PieceColor.Red ? 0 : 1)
            : (int?)null;

        var scores = new Dictionary<int, int>();
        if (_state.WinnerColor.HasValue)
        {
            int ws = _state.WinnerColor.Value == PieceColor.Red ? 0 : 1;
            scores[ws]     =  1;
            scores[1 - ws] = -1;
        }
        return new GameResult
        {
            IsFinished = true,
            WinnerSeat = winnerSeat,
            ResultType = _state.ResultType,
            SeatScores = scores
        };
    }

    public void Reset()
    {
        _state.Board        = new Board();
        _state.TurnNumber   = 0;
        _state.IsFinished   = false;
        _state.WinnerColor  = null;
        _state.ResultType   = "Ongoing";
        _state.ActiveColor  = PieceColor.Red;
        _state.LastMove     = null;
    }

    internal XiangQiState InternalState => _state;
}
