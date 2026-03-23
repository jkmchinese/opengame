namespace OpenGame.GameModules.XiangQi;

public enum PieceType { General, Advisor, Elephant, Horse, Chariot, Cannon, Pawn }
public enum PieceColor { Red, Black }

public readonly record struct Piece(PieceType Type, PieceColor Color);
