using System.Collections.Generic;

namespace OpenGame.Platform.Input;

public enum InputSource
{
    Mouse = 1,
    Touch = 2,
    Remote = 3,
    Keyboard = 4
}

public sealed class InputCommand
{
    public string CommandType { get; init; } = string.Empty;
    public InputSource Source { get; init; }
    public Dictionary<string, object> Payload { get; init; } = new();
}
