using OpenGame.Core.Models;

namespace OpenGame.Core.Interfaces;

public interface IGameModule
{
    GameType GameType { get; }

    void Init(DifficultyLevel difficulty);

    void StartMatch(int seed);

    bool ApplyAction(GameAction action);

    GameSnapshot GetState();

    GameResult JudgeResult();

    void Reset();
}
