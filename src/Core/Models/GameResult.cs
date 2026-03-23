using System.Collections.Generic;

namespace OpenGame.Core.Models;

public sealed class GameResult
{
    public bool IsFinished { get; init; }
    public int? WinnerSeat { get; init; }
    public string ResultType { get; init; } = string.Empty;
    public Dictionary<int, int> SeatScores { get; init; } = new();
}
