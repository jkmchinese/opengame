using System.Collections.Generic;

namespace OpenGame.GameModules.XiangQi;

public static class MoveGenerator
{
    public static List<XiangQiMove> GetLegalMoves(Board board, PieceColor color)
    {
        var pseudo = GetPseudoLegalMoves(board, color);
        var legal  = new List<XiangQiMove>(pseudo.Count);
        foreach (var move in pseudo)
        {
            var after = board.ApplyMove(move);
            if (!CheckDetector.IsInCheck(after, color) &&
                !CheckDetector.HasFlyingGeneral(after))
                legal.Add(move);
        }
        return legal;
    }

    public static List<XiangQiMove> GetPseudoLegalMoves(Board board, PieceColor color)
    {
        var moves = new List<XiangQiMove>(64);
        for (int c = 0; c < 9; c++)
            for (int r = 0; r < 10; r++)
            {
                var p = board.Get(c, r);
                if (p is null || p.Value.Color != color) continue;
                AddMovesForPiece(board, c, r, p.Value, moves);
            }
        return moves;
    }

    // ─── per-piece helpers ────────────────────────────────────────────────────

    private static void AddMovesForPiece(Board board, int col, int row, Piece piece,
                                         List<XiangQiMove> moves)
    {
        switch (piece.Type)
        {
            case PieceType.General:  AddGeneralMoves (board, col, row, piece.Color, moves); break;
            case PieceType.Advisor:  AddAdvisorMoves (board, col, row, piece.Color, moves); break;
            case PieceType.Elephant: AddElephantMoves(board, col, row, piece.Color, moves); break;
            case PieceType.Horse:    AddHorseMoves   (board, col, row, piece.Color, moves); break;
            case PieceType.Chariot:  AddChariotMoves (board, col, row, piece.Color, moves); break;
            case PieceType.Cannon:   AddCannonMoves  (board, col, row, piece.Color, moves); break;
            case PieceType.Pawn:     AddPawnMoves    (board, col, row, piece.Color, moves); break;
        }
    }

    private static bool IsInPalace(int col, int row, PieceColor color) =>
        col >= 3 && col <= 5 &&
        (color == PieceColor.Red ? row <= 2 : row >= 7);

    /// Add a move only if target is in-bounds and not occupied by own piece.
    private static void TryAdd(Board board, int fc, int fr, int tc, int tr,
                                PieceColor color, List<XiangQiMove> moves)
    {
        if (!board.InBounds(tc, tr)) return;
        var target = board.Get(tc, tr);
        if (target is not null && target.Value.Color == color) return;
        moves.Add(new XiangQiMove(fc, fr, tc, tr));
    }

    private static void AddGeneralMoves(Board board, int col, int row,
                                        PieceColor color, List<XiangQiMove> moves)
    {
        int[,] dirs = { {0,1},{0,-1},{1,0},{-1,0} };
        for (int i = 0; i < 4; i++)
        {
            int nc = col + dirs[i, 0], nr = row + dirs[i, 1];
            if (!IsInPalace(nc, nr, color)) continue;
            TryAdd(board, col, row, nc, nr, color, moves);
        }
    }

    private static void AddAdvisorMoves(Board board, int col, int row,
                                        PieceColor color, List<XiangQiMove> moves)
    {
        int[,] dirs = { {1,1},{1,-1},{-1,1},{-1,-1} };
        for (int i = 0; i < 4; i++)
        {
            int nc = col + dirs[i, 0], nr = row + dirs[i, 1];
            if (!IsInPalace(nc, nr, color)) continue;
            TryAdd(board, col, row, nc, nr, color, moves);
        }
    }

    private static void AddElephantMoves(Board board, int col, int row,
                                          PieceColor color, List<XiangQiMove> moves)
    {
        int[,] dirs = { {2,2},{2,-2},{-2,2},{-2,-2} };
        for (int i = 0; i < 4; i++)
        {
            int nc = col + dirs[i, 0], nr = row + dirs[i, 1];
            if (!board.InBounds(nc, nr)) continue;
            if (color == PieceColor.Red   && nr >= 5) continue; // cannot cross river
            if (color == PieceColor.Black && nr <= 4) continue;
            int mc = col + dirs[i, 0] / 2, mr = row + dirs[i, 1] / 2;
            if (board.Get(mc, mr) is not null) continue; // blocked
            TryAdd(board, col, row, nc, nr, color, moves);
        }
    }

    private static void AddHorseMoves(Board board, int col, int row,
                                       PieceColor color, List<XiangQiMove> moves)
    {
        // (blockDc, blockDr, destDc, destDr) — block square MUST be empty
        (int bc, int br, int dc, int dr)[] patterns =
        {
            ( 1,  0,  2,  1), ( 1,  0,  2, -1),
            (-1,  0, -2,  1), (-1,  0, -2, -1),
            ( 0,  1,  1,  2), ( 0,  1, -1,  2),
            ( 0, -1,  1, -2), ( 0, -1, -1, -2)
        };
        foreach (var (bc, br, dc, dr) in patterns)
        {
            int blc = col + bc, blr = row + br;
            if (!board.InBounds(blc, blr) || board.Get(blc, blr) is not null) continue;
            TryAdd(board, col, row, col + dc, row + dr, color, moves);
        }
    }

    private static void AddChariotMoves(Board board, int col, int row,
                                         PieceColor color, List<XiangQiMove> moves)
    {
        int[,] dirs = { {1,0},{-1,0},{0,1},{0,-1} };
        for (int i = 0; i < 4; i++)
        {
            int nc = col + dirs[i, 0], nr = row + dirs[i, 1];
            while (board.InBounds(nc, nr))
            {
                var target = board.Get(nc, nr);
                if (target is not null)
                {
                    if (target.Value.Color != color)
                        moves.Add(new XiangQiMove(col, row, nc, nr));
                    break;
                }
                moves.Add(new XiangQiMove(col, row, nc, nr));
                nc += dirs[i, 0]; nr += dirs[i, 1];
            }
        }
    }

    private static void AddCannonMoves(Board board, int col, int row,
                                        PieceColor color, List<XiangQiMove> moves)
    {
        int[,] dirs = { {1,0},{-1,0},{0,1},{0,-1} };
        for (int i = 0; i < 4; i++)
        {
            int nc = col + dirs[i, 0], nr = row + dirs[i, 1];
            bool hasScreen = false;
            while (board.InBounds(nc, nr))
            {
                var target = board.Get(nc, nr);
                if (!hasScreen)
                {
                    if (target is null)
                        moves.Add(new XiangQiMove(col, row, nc, nr));
                    else
                        hasScreen = true;
                }
                else
                {
                    if (target is not null)
                    {
                        if (target.Value.Color != color)
                            moves.Add(new XiangQiMove(col, row, nc, nr));
                        break;
                    }
                }
                nc += dirs[i, 0]; nr += dirs[i, 1];
            }
        }
    }

    private static void AddPawnMoves(Board board, int col, int row,
                                      PieceColor color, List<XiangQiMove> moves)
    {
        bool crossed;
        int forward;
        if (color == PieceColor.Red)
        {
            forward = 1;          // red advances toward higher rows
            crossed = row >= 5;
        }
        else
        {
            forward = -1;         // black advances toward lower rows
            crossed = row <= 4;
        }
        TryAdd(board, col, row, col, row + forward, color, moves);
        if (crossed)
        {
            TryAdd(board, col, row, col + 1, row, color, moves);
            TryAdd(board, col, row, col - 1, row, color, moves);
        }
    }
}
