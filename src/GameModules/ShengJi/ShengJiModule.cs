using OpenGame.Core.Interfaces;
using OpenGame.Core.Models;

namespace OpenGame.GameModules.ShengJi;

public sealed class ShengJiModule : IGameModule
{
    private GameSnapshot _snapshot = new() { GameType = GameType.ShengJi };

    public GameType GameType => GameType.ShengJi;

    public void Init(DifficultyLevel difficulty)
    {
        _snapshot = new GameSnapshot
        {
            GameType = GameType.ShengJi,
            TurnNumber = 0,
            ActiveSeat = 0,
            Phase = "Init"
        };
    }

    public void StartMatch(int seed)
    {
        _snapshot = new GameSnapshot
        {
            GameType = GameType.ShengJi,
            TurnNumber = 1,
            ActiveSeat = seed % 4,
            Phase = "Deal"
        };
    }

    public bool ApplyAction(GameAction action)
    {
        _snapshot = new GameSnapshot
        {
            GameType = GameType.ShengJi,
            TurnNumber = _snapshot.TurnNumber + 1,
            ActiveSeat = (_snapshot.ActiveSeat + 1) % 4,
            Phase = action.ActionType
        };
        return true;
    }

    public GameSnapshot GetState() => _snapshot;

    public GameResult JudgeResult()
    {
        return new GameResult
        {
            IsFinished = false,
            ResultType = "Ongoing"
        };
    }

    public void Reset()
    {
        _snapshot = new GameSnapshot { GameType = GameType.ShengJi, Phase = "Reset" };
    }
}
