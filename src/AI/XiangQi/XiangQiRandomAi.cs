using System;
using System.Collections.Generic;
using OpenGame.Core.Models;
using OpenGame.GameModules.XiangQi;

namespace OpenGame.AI.XiangQi;

/// <summary>
/// Random-move AI for Xiang Qi. Picks a uniformly random legal move each turn.
/// Used as the Black-side opponent in the Godot UI.
/// </summary>
public sealed class XiangQiRandomAi
{
    public GameAction Decide(XiangQiState state, int seed)
    {
        var moves = MoveGenerator.GetLegalMoves(state.Board, state.ActiveColor);
        int actorSeat = state.ActiveColor == PieceColor.Red ? 0 : 1;

        if (moves.Count == 0)
        {
            // Safety fallback — should never be reached because the module marks
            // the game as finished (checkmate / stalemate) before the AI is called.
            return new GameAction
            {
                ActionType = "Surrender",
                ActorSeat  = actorSeat,
                Payload    = new Dictionary<string, object>()
            };
        }

        var rng  = new Random(seed);
        var move = moves[rng.Next(moves.Count)];

        return new GameAction
        {
            ActionType = "Move",
            ActorSeat  = actorSeat,
            Payload    = new Dictionary<string, object>
            {
                ["FromCol"] = move.FromCol,
                ["FromRow"] = move.FromRow,
                ["ToCol"]   = move.ToCol,
                ["ToRow"]   = move.ToRow,
            }
        };
    }
}
