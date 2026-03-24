using Godot;
using OpenGame.Core.Models;
using OpenGame.GameModules.XiangQi;

namespace OpenGame.Godot;

public partial class XiangQiUI : GameUIBase
{
    private XiangQiModule _xiangQiModule;
    private GridContainer _boardGrid;

    protected override void OnGameReady()
    {
        _xiangQiModule = new XiangQiModule();
        _xiangQiModule.Init(DifficultyLevel.Easy);
        _xiangQiModule.StartMatch(42);

        _boardGrid = GetNode<GridContainer>("VBoxContainer/BoardGrid");
        SetupBoard();
    }

    private void SetupBoard()
    {
        for (int row = 0; row < 10; row++)
        {
            for (int col = 0; col < 9; col++)
            {
                var button = new Button();
                button.Text = $"{col},{row}";
                button.CustomMinimumSize = new Vector2(40, 40);
                int captureCol = col, captureRow = row;
                button.Pressed += () => OnBoardClicked(captureCol, captureRow);
                _boardGrid.AddChild(button);
            }
        }
    }

    private void OnBoardClicked(int col, int row)
    {
        GD.Print($"Clicked {col},{row}");
    }
}
