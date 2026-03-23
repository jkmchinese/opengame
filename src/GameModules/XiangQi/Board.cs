using System;
using System.Collections.Generic;

namespace OpenGame.GameModules.XiangQi;

/// <summary>
/// 9-column x 10-row board. Indexed as [col, row].
/// Col 0-8 left-to-right, Row 0-9 Red-side to Black-side.
/// </summary>
public sealed class Board
{
    private readonly Piece?[,] _grid = new Piece?[9, 10];

    public Piece? Get(int col, int row) => _grid[col, row];
    public void Set(int col, int row, Piece? piece) => _grid[col, row] = piece;
    public bool InBounds(int col, int row) => col >= 0 && col < 9 && row >= 0 && row < 10;

    public Board Clone()
    {
        var b = new Board();
        Array.Copy(_grid, b._grid, _grid.Length);
        return b;
    }

    public Board ApplyMove(XiangQiMove move)
    {
        var b = Clone();
        b._grid[move.ToCol, move.ToRow] = b._grid[move.FromCol, move.FromRow];
        b._grid[move.FromCol, move.FromRow] = null;
        return b;
    }

    /// <summary>Find the general's position for the given color.</summary>
    public (int col, int row) FindGeneral(PieceColor color)
    {
        for (int c = 0; c < 9; c++)
            for (int r = 0; r < 10; r++)
                if (_grid[c, r] is Piece p && p.Type == PieceType.General && p.Color == color)
                    return (c, r);
        throw new InvalidOperationException($"General for {color} not found");
    }

    public int CountPieces(PieceColor color)
    {
        int count = 0;
        for (int c = 0; c < 9; c++)
            for (int r = 0; r < 10; r++)
                if (_grid[c, r] is Piece p && p.Color == color) count++;
        return count;
    }

    /// <summary>Standard starting position.</summary>
    public static Board Initial()
    {
        var b = new Board();
        // Red (rows 0-4)
        b.Set(0, 0, new Piece(PieceType.Chariot,  PieceColor.Red));
        b.Set(1, 0, new Piece(PieceType.Horse,    PieceColor.Red));
        b.Set(2, 0, new Piece(PieceType.Elephant, PieceColor.Red));
        b.Set(3, 0, new Piece(PieceType.Advisor,  PieceColor.Red));
        b.Set(4, 0, new Piece(PieceType.General,  PieceColor.Red));
        b.Set(5, 0, new Piece(PieceType.Advisor,  PieceColor.Red));
        b.Set(6, 0, new Piece(PieceType.Elephant, PieceColor.Red));
        b.Set(7, 0, new Piece(PieceType.Horse,    PieceColor.Red));
        b.Set(8, 0, new Piece(PieceType.Chariot,  PieceColor.Red));
        b.Set(1, 2, new Piece(PieceType.Cannon,   PieceColor.Red));
        b.Set(7, 2, new Piece(PieceType.Cannon,   PieceColor.Red));
        for (int c = 0; c < 9; c += 2)
            b.Set(c, 3, new Piece(PieceType.Pawn, PieceColor.Red));
        // Black (rows 5-9)
        b.Set(0, 9, new Piece(PieceType.Chariot,  PieceColor.Black));
        b.Set(1, 9, new Piece(PieceType.Horse,    PieceColor.Black));
        b.Set(2, 9, new Piece(PieceType.Elephant, PieceColor.Black));
        b.Set(3, 9, new Piece(PieceType.Advisor,  PieceColor.Black));
        b.Set(4, 9, new Piece(PieceType.General,  PieceColor.Black));
        b.Set(5, 9, new Piece(PieceType.Advisor,  PieceColor.Black));
        b.Set(6, 9, new Piece(PieceType.Elephant, PieceColor.Black));
        b.Set(7, 9, new Piece(PieceType.Horse,    PieceColor.Black));
        b.Set(8, 9, new Piece(PieceType.Chariot,  PieceColor.Black));
        b.Set(1, 7, new Piece(PieceType.Cannon,   PieceColor.Black));
        b.Set(7, 7, new Piece(PieceType.Cannon,   PieceColor.Black));
        for (int c = 0; c < 9; c += 2)
            b.Set(c, 6, new Piece(PieceType.Pawn, PieceColor.Black));
        return b;
    }
}
