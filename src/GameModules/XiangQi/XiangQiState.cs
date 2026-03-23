namespace OpenGame.GameModules.XiangQi;

public sealed class XiangQiState
{
    public Board Board { get; set; } = Board.Initial();
    public PieceColor ActiveColor { get; set; } = PieceColor.Red;
    public int TurnNumber { get; set; }
    public bool IsFinished { get; set; }
    public PieceColor? WinnerColor { get; set; }
    public string ResultType { get; set; } = "Ongoing"; // Checkmate | Stalemate | Surrender
    public XiangQiMove? LastMove { get; set; }
}
