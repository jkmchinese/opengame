using System.Collections.Generic;

namespace OpenGame.Core.Models;

public sealed class GameSnapshot
{
    public GameType GameType { get; init; }
    public int TurnNumber { get; init; }
    public int ActiveSeat { get; init; }
    public string Phase { get; init; } = string.Empty;
    public Dictionary<string, object> Data { get; init; } = new();
}
