using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenGame.Core.Models;
using OpenGame.GameModules.XiangQi;
using OpenGame.AI.XiangQi;

namespace OpenGame.Godot;

public partial class XiangQiUI : GameUIBase
{
    private const int HumanSeat = 0; // Human plays Red

    [Export] public Texture2D? BoardTexture { get; set; }
    [Export] public Texture2D? RedPieceTokenTexture { get; set; }
    [Export] public Texture2D? BlackPieceTokenTexture { get; set; }
    [Export] public Texture2D? RedGeneralTexture { get; set; }
    [Export] public Texture2D? RedAdvisorTexture { get; set; }
    [Export] public Texture2D? RedElephantTexture { get; set; }
    [Export] public Texture2D? RedChariotTexture { get; set; }
    [Export] public Texture2D? RedHorseTexture { get; set; }
    [Export] public Texture2D? RedCannonTexture { get; set; }
    [Export] public Texture2D? RedPawnTexture { get; set; }
    [Export] public Texture2D? BlackGeneralTexture { get; set; }
    [Export] public Texture2D? BlackAdvisorTexture { get; set; }
    [Export] public Texture2D? BlackElephantTexture { get; set; }
    [Export] public Texture2D? BlackChariotTexture { get; set; }
    [Export] public Texture2D? BlackHorseTexture { get; set; }
    [Export] public Texture2D? BlackCannonTexture { get; set; }
    [Export] public Texture2D? BlackPawnTexture { get; set; }

    private XiangQiModule _xiangQiModule = new();
    private XiangQiRandomAi _ai = new();
    private int _matchSeed = 42;
    private DifficultyLevel _difficulty = DifficultyLevel.Easy;

    private (int col, int row)? _selectedCell = null;
    private List<XiangQiMove> _legalMoves = new();

    private readonly List<string> _opHistory = new();
    private string _logFileName = "(none)";

    private Label? _titleLabel;
    private Label? _statusLabel;
    private Label? _hintLabel;
    private Label? _debugLabel;
    private Label? _historyLabel;
    private TextureRect? _boardBackground;
    private GridContainer? _boardGrid;
    private Button? _copyDebugButton;
    private Button? _saveDebugButton;
    // [col, row] — row 0 is Red's home row, row 9 is Black's home row
    private readonly Button?[,] _boardButtons = new Button?[9, 10];
    private (int fromCol, int fromRow, int toCol, int toRow)? _lastMove;

    protected override void OnGameReady()
    {
        var bootstrap = GetNodeOrNull<BootstrapManager>("/root/BootstrapManager");
        var session   = bootstrap?.GetSession() ?? GameSession.Current;
        _difficulty   = session.Difficulty;
        _matchSeed    = session.Seed;

        _xiangQiModule = new XiangQiModule();
        _xiangQiModule.Init(_difficulty);
        _xiangQiModule.StartMatch(_matchSeed);

        MatchLogger.StartSession("XiangQi", _difficulty, _matchSeed);
        _logFileName = Path.GetFileName(MatchLogger.CurrentLogPath);
        MatchLogger.Log($"Scene ready. HumanSeat={HumanSeat} Difficulty={_difficulty}");

        _titleLabel   = GetNodeOrNull<Label>("VBoxContainer/TitleLabel");
        _statusLabel  = GetNode<Label>("VBoxContainer/StatusLabel");
        _hintLabel    = GetNodeOrNull<Label>("VBoxContainer/HintLabel");
        _debugLabel   = GetNodeOrNull<Label>("VBoxContainer/DebugPanel/DebugVBox/DebugLabel");
        _historyLabel = GetNodeOrNull<Label>("VBoxContainer/HistoryLabel");
        _boardBackground = GetNodeOrNull<TextureRect>("VBoxContainer/BoardArea/BoardBackground");
        _boardGrid    = GetNode<GridContainer>("VBoxContainer/BoardArea/BoardGrid");
        _copyDebugButton = GetNodeOrNull<Button>("VBoxContainer/DebugPanel/DebugVBox/DebugButtonContainer/CopyDebugButton");
        _saveDebugButton = GetNodeOrNull<Button>("VBoxContainer/DebugPanel/DebugVBox/DebugButtonContainer/SaveDebugButton");
        ConfigureDebugPanel(
            GetNodeOrNull<Button>("VBoxContainer/DebugToggleButton"),
            GetNodeOrNull<Control>("VBoxContainer/DebugPanel"));

        var exitButton = GetNodeOrNull<Button>("VBoxContainer/ButtonContainer/ExitButton");
        var backButton = GetNodeOrNull<Button>("VBoxContainer/BackButton");
        if (exitButton is not null) exitButton.Pressed += OnSurrenderPressed;
        if (_copyDebugButton is not null) _copyDebugButton.Pressed += OnCopyDebugPressed;
        if (_saveDebugButton is not null) _saveDebugButton.Pressed += OnSaveDebugPressed;
        if (backButton is not null) backButton.Pressed += Exit;

        ApplyCommonGameLayoutStyle(
            _titleLabel,
            _statusLabel,
            GetNodeOrNull<HBoxContainer>("VBoxContainer/ButtonContainer"),
            backButton);
        if (_hintLabel is not null)
        {
            _hintLabel.AddThemeColorOverride("font_color", new Color("#d5c39f"));
            _hintLabel.AddThemeFontSizeOverride("font_size", 15);
        }

        if (_titleLabel is not null)
            _titleLabel.Text = $"象棋  难度:{_difficulty}  日志:{_logFileName}";

        if (_boardBackground is not null)
        {
            _boardBackground.Texture = BoardTexture;
            _boardBackground.SelfModulate = BoardTexture is null
                ? new Color("#a48a63")
                : Colors.White;
        }

        SetupBoard();
        RefreshBoard();
        UpdateStatus();
    }

    public override void _ExitTree()
    {
        MatchLogger.EndSession("SceneExit");
    }

    // ─── board setup ──────────────────────────────────────────────────────────

    private void SetupBoard()
    {
        if (_boardGrid is null) return;

        foreach (Node child in _boardGrid.GetChildren())
            child.QueueFree();

        // Display row 0 (top of grid) = game row 9 (Black's back rank)
        // Display row 9 (bottom)      = game row 0 (Red's  back rank)
        for (int displayRow = 0; displayRow < 10; displayRow++)
        {
            int gameRow = 9 - displayRow;
            for (int col = 0; col < 9; col++)
            {
                int c = col, r = gameRow;
                var btn = new Button
                {
                    Text              = "·",
                    CustomMinimumSize = new Vector2(44, 44),
                    ClipText          = false
                };
                btn.AddThemeStyleboxOverride("normal", BuildBoardCellStyle("#f2e6c8", "#8f7346"));
                btn.AddThemeStyleboxOverride("pressed", BuildBoardCellStyle("#e0d0ab", "#7f663d"));
                btn.Pressed += () => OnCellClicked(c, r);
                _boardGrid.AddChild(btn);
                _boardButtons[col, gameRow] = btn;
            }
        }
    }

    // ─── display refresh ──────────────────────────────────────────────────────

    private void RefreshBoard()
    {
        if (_boardGrid is null) return;
        var state    = _xiangQiModule.InternalState;
        bool finished = state.IsFinished;

        for (int col = 0; col < 9; col++)
        {
            for (int row = 0; row < 10; row++)
            {
                var btn = _boardButtons[col, row];
                if (btn is null) continue;

                var piece = state.Board.Get(col, row);
                if (piece is null)
                {
                    btn.Text = "·";
                    btn.Icon = null;
                }
                else
                {
                    btn.Text = GetPieceLabel(piece.Value);
                    btn.Icon = GetPieceTexture(piece.Value);
                    btn.AddThemeColorOverride("font_color", piece.Value.Color == PieceColor.Red
                        ? new Color("#8f1f18")
                        : new Color("#202020"));
                }
                btn.Disabled = finished;
                btn.Modulate = Colors.White;

                // Yellow: selected piece
                if (_selectedCell.HasValue &&
                    _selectedCell.Value.col == col && _selectedCell.Value.row == row)
                    btn.Modulate = new Color(1.0f, 1.0f, 0.2f);
                // Green: legal move target
                else if (_legalMoves.Any(m => m.ToCol == col && m.ToRow == row))
                    btn.Modulate = new Color(0.4f, 1.0f, 0.4f);
                // Cyan: last move from/to
                else if (_lastMove.HasValue &&
                    ((_lastMove.Value.fromCol == col && _lastMove.Value.fromRow == row) ||
                     (_lastMove.Value.toCol == col && _lastMove.Value.toRow == row)))
                    btn.Modulate = new Color(0.55f, 0.88f, 1.0f);
            }
        }
    }

    private void UpdateStatus()
    {
        if (_statusLabel is null) return;
        var state = _xiangQiModule.InternalState;

        if (state.IsFinished)
        {
            string winner = state.WinnerColor.HasValue
                ? (state.WinnerColor.Value == PieceColor.Red ? "红方" : "黑方")
                : "平局";
            _statusLabel.Text = $"游戏结束  结果:{FormatResultType(state.ResultType)}  胜方:{winner}";
        }
        else
        {
            bool   inCheck = CheckDetector.IsInCheck(state.Board, state.ActiveColor);
            string check   = inCheck ? "  【将军!】" : "";
            string whose   = state.ActiveColor == PieceColor.Red ? "红方（你）" : "黑方（AI）";
            _statusLabel.Text = $"第 {state.TurnNumber} 回合  走棋方: {whose}{check}";
        }

        if (_hintLabel is not null)
        {
            string hint = _selectedCell.HasValue
                ? BuildSelectedMoveHint()
                : (_lastMove.HasValue
                    ? $"上一步: {ColRow(_lastMove.Value.fromCol, _lastMove.Value.fromRow)} -> {ColRow(_lastMove.Value.toCol, _lastMove.Value.toRow)}"
                    : "提示: 点击己方棋子查看可走位置");
            _hintLabel.Text = hint;
        }

        UpdateDebugPanel();
    }

    // ─── interaction ──────────────────────────────────────────────────────────

    private void OnCellClicked(int col, int row)
    {
        var state = _xiangQiModule.InternalState;
        if (state.IsFinished || state.ActiveColor != PieceColor.Red) return;

        var piece = state.Board.Get(col, row);

        if (!_selectedCell.HasValue)
        {
            // First click: select a Red piece
            if (piece is not null && piece.Value.Color == PieceColor.Red)
                SelectCell(col, row);
        }
        else
        {
            var (sCol, sRow) = _selectedCell.Value;
            bool isLegalTarget = _legalMoves.Any(m => m.ToCol == col && m.ToRow == row);

            if (isLegalTarget)
            {
                // Move chosen — hand off to ApplyHumanMove which handles AI + refresh
                ApplyHumanMove(sCol, sRow, col, row);
                return;
            }
            else if (piece is not null && piece.Value.Color == PieceColor.Red)
            {
                // Re-select a different own piece
                SelectCell(col, row);
            }
            else
            {
                ClearSelection();
            }
        }

        RefreshBoard();
        UpdateStatus();
    }

    private void SelectCell(int col, int row)
    {
        _selectedCell = (col, row);
        _legalMoves   = MoveGenerator.GetLegalMoves(
            _xiangQiModule.InternalState.Board, PieceColor.Red)
            .Where(m => m.FromCol == col && m.FromRow == row)
            .ToList();
    }

    private void ClearSelection()
    {
        _selectedCell = null;
        _legalMoves.Clear();
    }

    private void ApplyHumanMove(int fromCol, int fromRow, int toCol, int toRow)
    {
        var stateSnap = _xiangQiModule.InternalState;
        var movingPiece = stateSnap.Board.Get(fromCol, fromRow);
        string pieceLabel = movingPiece.HasValue ? GetPieceLabel(movingPiece.Value) : "?";

        var action = new GameAction
        {
            ActionType = "Move",
            ActorSeat  = HumanSeat,
            Payload    = new Dictionary<string, object>
            {
                ["FromCol"] = fromCol,
                ["FromRow"] = fromRow,
                ["ToCol"]   = toCol,
                ["ToRow"]   = toRow,
            }
        };

        bool ok = _xiangQiModule.ApplyAction(action);
        string humanLog = $"人(红) {pieceLabel} ({fromCol},{fromRow})→({toCol},{toRow})";
        MatchLogger.Log($"HUMAN move: {humanLog} accepted={ok}");
        if (ok) AddHistory($"T{stateSnap.TurnNumber} 红{pieceLabel} {ColRow(fromCol, fromRow)}→{ColRow(toCol, toRow)}");
        if (ok) _lastMove = (fromCol, fromRow, toCol, toRow);
        ClearSelection();

        if (!ok)
        {
            RefreshBoard();
            UpdateStatus();
            return;
        }

        // Let Black AI respond if game not over
        if (!_xiangQiModule.InternalState.IsFinished)
            RunAiTurn();

        RefreshBoard();
        UpdateStatus();

        var state = _xiangQiModule.InternalState;
        if (state.IsFinished)
        {
            string winner = state.WinnerColor.HasValue
                ? (state.WinnerColor.Value == PieceColor.Red ? "红方" : "黑方")
                : "平局";
            MatchLogger.Log($"RESULT finished=true winner={winner} turns={state.TurnNumber}");
            ShowResult(winner);
        }
    }

    private void RunAiTurn()
    {
        var state = _xiangQiModule.InternalState;
        if (state.IsFinished || state.ActiveColor != PieceColor.Black) return;

        int seed     = _matchSeed ^ (state.TurnNumber * 1337);
        var aiAction = _ai.Decide(state, seed);

        // Capture move details before applying
        int fc = aiAction.Payload.TryGetValue("FromCol", out var fcObj) && fcObj is int fci ? fci : -1;
        int fr = aiAction.Payload.TryGetValue("FromRow", out var frObj) && frObj is int fri ? fri : -1;
        int tc = aiAction.Payload.TryGetValue("ToCol",   out var tcObj) && tcObj is int tci ? tci : -1;
        int tr = aiAction.Payload.TryGetValue("ToRow",   out var trObj) && trObj is int tri ? tri : -1;
        var aiPiece = (fc >= 0 && fr >= 0) ? state.Board.Get(fc, fr) : null;
        string aiPieceLabel = aiPiece.HasValue ? GetPieceLabel(aiPiece.Value) : "?";

        bool ok = _xiangQiModule.ApplyAction(aiAction);
        string aiLog = $"AI(黑) {aiPieceLabel} ({fc},{fr})→({tc},{tr})";
        MatchLogger.Log($"AI move: {aiLog} accepted={ok}");
        if (ok) AddHistory($"T{state.TurnNumber} 黑{aiPieceLabel} {ColRow(fc, fr)}→{ColRow(tc, tr)}");
        if (ok) _lastMove = (fc, fr, tc, tr);
        UpdateDebugPanel();
    }

    private void OnSurrenderPressed()
    {
        MatchLogger.Log("HUMAN action=Surrender");
        _xiangQiModule.ApplyAction(new GameAction
        {
            ActionType = "Surrender",
            ActorSeat  = HumanSeat,
            Payload    = new Dictionary<string, object>()
        });
        AddHistory("红方认输");
        ClearSelection();
        RefreshBoard();
        UpdateStatus();
        var state = _xiangQiModule.InternalState;
        string winner = state.WinnerColor.HasValue
            ? (state.WinnerColor.Value == PieceColor.Red ? "红方" : "黑方")
            : "平局";
        MatchLogger.Log($"RESULT surrender winner={winner}");
        ShowResult(winner);
    }

    private void OnCopyDebugPressed()
    {
        CopyDebugSummaryToClipboard("象棋", BuildDebugSummaryText());
        MatchLogger.Log("DEBUG SUMMARY copied to clipboard");
        AddHistory("已复制调试摘要");
        UpdateStatus();
    }

    private void OnSaveDebugPressed()
    {
        string path = SaveDebugSummaryToFile("XiangQi", BuildDebugSummaryText());
        MatchLogger.Log($"DEBUG SUMMARY saved path={path}");
        AddHistory($"已导出摘要 {Path.GetFileName(path)}");
        UpdateStatus();
    }

    // ─── helpers ──────────────────────────────────────────────────────────────

    private void UpdateDebugPanel()
    {
        if (_debugLabel is null) return;

        var state = _xiangQiModule.InternalState;
        string selected = _selectedCell.HasValue
            ? $"{ColRow(_selectedCell.Value.col, _selectedCell.Value.row)}"
            : "无";

        _debugLabel.Text =
            $"调试信息:\n" +
            $"Seed: {_matchSeed}  难度: {_difficulty}\n" +
            $"日志文件: {_logFileName}\n" +
            $"当前执子: {FormatColor(state.ActiveColor)}  已结束: {(state.IsFinished ? "是" : "否")}\n" +
            $"已选棋子: {selected}  合法着点数: {_legalMoves.Count}\n" +
            $"结果类型: {FormatResultType(state.ResultType)}";
    }

    private void AddHistory(string entry)
    {
        _opHistory.Add(entry);
        if (_opHistory.Count > 20) _opHistory.RemoveAt(0);
        if (_historyLabel is not null)
            _historyLabel.Text = "操作历史（最近10步）:\n" + string.Join("\n", Enumerable.Reverse(_opHistory).Take(10));
    }

    // col 0-8 → a-i, row 0-9 as-is
    private static string ColRow(int col, int row)
    {
        if (col < 0 || row < 0) return "?";
        return $"{(char)('a' + col)}{row}";
    }

    private static string FormatColor(PieceColor color) =>
        color == PieceColor.Red ? "红方" : "黑方";

    private static string FormatResultType(string resultType) => resultType switch
    {
        "Checkmate" => "将死",
        "Stalemate" => "困毙",
        "Surrender" => "认输",
        "Draw" => "平局",
        _ => string.IsNullOrWhiteSpace(resultType) ? "进行中" : resultType
    };

    private static StyleBoxFlat BuildBoardCellStyle(string fillColorHex, string borderColorHex)
    {
        return new StyleBoxFlat
        {
            BgColor = new Color(fillColorHex),
            BorderColor = new Color(borderColorHex),
            BorderWidthBottom = 1,
            BorderWidthTop = 1,
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusBottomRight = 4
        };
    }

    private string BuildSelectedMoveHint()
    {
        if (!_selectedCell.HasValue || _legalMoves.Count == 0)
        {
            return "已选中棋子，但没有合法走法";
        }

        var selected = _selectedCell.Value;
        string from = ColRow(selected.col, selected.row);
        var targets = _legalMoves
            .Select(m => ColRow(m.ToCol, m.ToRow))
            .Distinct()
            .Take(8);

        return $"已选 {from}，可走: {string.Join(" ", targets)}";
    }

    private string BuildDebugSummaryText()
    {
        var state = _xiangQiModule.InternalState;
        string selected = _selectedCell.HasValue
            ? ColRow(_selectedCell.Value.col, _selectedCell.Value.row)
            : "无";

        return
            $"游戏: 象棋\n" +
            $"Seed: {_matchSeed}\n" +
            $"难度: {_difficulty}\n" +
            $"日志文件: {_logFileName}\n" +
            $"回合: {state.TurnNumber}\n" +
            $"当前执子: {FormatColor(state.ActiveColor)}\n" +
            $"是否结束: {(state.IsFinished ? "是" : "否")}\n" +
            $"结果: {FormatResultType(state.ResultType)}\n" +
            $"已选棋子: {selected}\n" +
            $"合法着点数: {_legalMoves.Count}\n" +
            $"最近历史:\n{string.Join("\n", Enumerable.Reverse(_opHistory).Take(10))}";
    }

    private static string GetPieceLabel(Piece piece) =>
        piece.Type switch
        {
            PieceType.General  => piece.Color == PieceColor.Red ? "将" : "将",
            PieceType.Advisor  => piece.Color == PieceColor.Red ? "仕" : "士",
            PieceType.Elephant => piece.Color == PieceColor.Red ? "相" : "象",
            PieceType.Chariot  => piece.Color == PieceColor.Red ? "车" : "車",
            PieceType.Horse    => piece.Color == PieceColor.Red ? "马" : "馬",
            PieceType.Cannon   => piece.Color == PieceColor.Red ? "炮" : "炮",
            PieceType.Pawn     => piece.Color == PieceColor.Red ? "兵" : "卒",
            _ => "?"
        };

    private Texture2D? GetPieceTexture(Piece piece)
    {
        Texture2D? typedTexture = (piece.Color, piece.Type) switch
        {
            (PieceColor.Red, PieceType.General) => RedGeneralTexture,
            (PieceColor.Red, PieceType.Advisor) => RedAdvisorTexture,
            (PieceColor.Red, PieceType.Elephant) => RedElephantTexture,
            (PieceColor.Red, PieceType.Chariot) => RedChariotTexture,
            (PieceColor.Red, PieceType.Horse) => RedHorseTexture,
            (PieceColor.Red, PieceType.Cannon) => RedCannonTexture,
            (PieceColor.Red, PieceType.Pawn) => RedPawnTexture,
            (PieceColor.Black, PieceType.General) => BlackGeneralTexture,
            (PieceColor.Black, PieceType.Advisor) => BlackAdvisorTexture,
            (PieceColor.Black, PieceType.Elephant) => BlackElephantTexture,
            (PieceColor.Black, PieceType.Chariot) => BlackChariotTexture,
            (PieceColor.Black, PieceType.Horse) => BlackHorseTexture,
            (PieceColor.Black, PieceType.Cannon) => BlackCannonTexture,
            (PieceColor.Black, PieceType.Pawn) => BlackPawnTexture,
            _ => null
        };

        if (typedTexture is not null)
        {
            return typedTexture;
        }

        return piece.Color == PieceColor.Red ? RedPieceTokenTexture : BlackPieceTokenTexture;
    }
}
