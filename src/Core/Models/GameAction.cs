using System.Collections.Generic;

namespace OpenGame.Core.Models;

public sealed class GameAction
{
    public string ActionType { get; init; } = string.Empty;
    public int ActorSeat { get; init; }
    public Dictionary<string, object> Payload { get; init; } = new();
}
