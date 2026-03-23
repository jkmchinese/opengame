using System;

namespace OpenGame.GameModules.XiangQi;

public static class CheckDetector
{
    public static bool IsInCheck(Board board, PieceColor color)
    {
        var (gc, gr) = board.FindGeneral(color);
        var opponent = color == PieceColor.Red ? PieceColor.Black : PieceColor.Red;
        var moves = MoveGenerator.GetPseudoLegalMoves(board, opponent);
        foreach (var m in moves)
            if (m.ToCol == gc && m.ToRow == gr) return true;
        return false;
    }

    /// <summary>
    /// Returns true when both generals are on the same column with no pieces between them.
    /// </summary>
    public static bool HasFlyingGeneral(Board board)
    {
        try
        {
            var (rc, rr) = board.FindGeneral(PieceColor.Red);
            var (bc, br) = board.FindGeneral(PieceColor.Black);
            if (rc != bc) return false;
            int lo = Math.Min(rr, br) + 1, hi = Math.Max(rr, br);
            for (int r = lo; r < hi; r++)
                if (board.Get(rc, r) is not null) return false;
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    public static bool IsCheckmate(Board board, PieceColor color) =>
        IsInCheck(board, color) && MoveGenerator.GetLegalMoves(board, color).Count == 0;

    public static bool IsStalemate(Board board, PieceColor color) =>
        !IsInCheck(board, color) && MoveGenerator.GetLegalMoves(board, color).Count == 0;
}
