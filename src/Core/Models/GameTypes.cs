namespace OpenGame.Core.Models;

public enum GameType
{
    DouDizhu = 1,
    XiangQi = 2,
    ShengJi = 3
}

public enum DifficultyLevel
{
    Easy = 1,
    Normal = 2,
    Hard = 3
}

public enum RuntimeState
{
    Uninitialized = 0,
    Lobby = 1,
    InGame = 2,
    Paused = 3,
    Result = 4
}
