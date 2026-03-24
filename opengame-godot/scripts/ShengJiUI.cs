using Godot;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenGame.Core.Models;
using OpenGame.GameModules.ShengJi;
using OpenGame.AI.ShengJi;

namespace OpenGame.Godot;

public partial class ShengJiUI : GameUIBase
{
    private const int HumanSeat = 0; // Seat 0 is the human player

    private ShengJiModule _shengJiModule = new();
    private ShengJiSimpleAi _ai = new();
    private int _matchSeed = 42;
    private DifficultyLevel _difficulty = DifficultyLevel.Easy;

    // Card indexes in the displayed hand that the player has toggled on
    private readonly HashSet<int> _selectedCardIndexes = new();
    private readonly List<string> _gameHistory = new();
    private string _logFileName = "(none)";

    private Label? _titleLabel;
    private Label? _statusLabel;
    private Label? _phaseHintLabel;
    private Label? _trumpLabel;
    private Label? _teamPointsLabel;
    private Label? _trickLabel;
    private Label? _oppHandsLabel;
    private Label? _debugLabel;
    private Label? _historyLabel;
    private Control? _handGrid;
    private Button? _playButton;
    private Button? _passButton;
    private Button? _copyDebugButton;
    private Button? _saveDebugButton;
    private Button? _backButton;
    private Button? _sortToggleButton;

    private bool _sortBySuit = false;
    private readonly List<int> _displayToHandIndex = new();

    protected override void OnGameReady()
    {
        var bootstrap = GetNodeOrNull<BootstrapManager>("/root/BootstrapManager");
        var session   = bootstrap?.GetSession() ?? GameSession.Current;
        _difficulty   = session.Difficulty;
        _matchSeed    = session.Seed;

        _shengJiModule = new ShengJiModule();
        _shengJiModule.Init(_difficulty);
        _shengJiModule.StartMatch(_matchSeed);

        MatchLogger.StartSession("ShengJi", _difficulty, _matchSeed);
        _logFileName = Path.GetFileName(MatchLogger.CurrentLogPath);
        MatchLogger.Log($"Scene ready. HumanSeat={HumanSeat} Difficulty={_difficulty}");

        _titleLabel      = GetNodeOrNull<Label>("VBoxContainer/TitleLabel");
        _statusLabel     = GetNode<Label>("VBoxContainer/StatusLabel");
        _phaseHintLabel  = GetNodeOrNull<Label>("VBoxContainer/PhaseHintLabel");
        _trumpLabel      = GetNode<Label>("VBoxContainer/InfoCards/TrumpCard/TrumpLabel");
        _teamPointsLabel = GetNode<Label>("VBoxContainer/InfoCards/ScoreCard/TeamPointsLabel");
        _trickLabel      = GetNode<Label>("VBoxContainer/InfoCards/TrickCard/TrickLabel");
        _oppHandsLabel   = GetNode<Label>("VBoxContainer/OppHandsLabel");
        _debugLabel      = GetNodeOrNull<Label>("VBoxContainer/DebugPanel/DebugVBox/DebugLabel");
        _historyLabel    = GetNodeOrNull<Label>("VBoxContainer/HistoryLabel");
        _handGrid        = GetNode<Control>("VBoxContainer/HandGrid");
        _playButton      = GetNode<Button>("VBoxContainer/ButtonContainer/PlayButton");
        _passButton      = GetNode<Button>("VBoxContainer/ButtonContainer/PassButton");
        _copyDebugButton = GetNodeOrNull<Button>("VBoxContainer/DebugPanel/DebugVBox/DebugButtonContainer/CopyDebugButton");
        _saveDebugButton = GetNodeOrNull<Button>("VBoxContainer/DebugPanel/DebugVBox/DebugButtonContainer/SaveDebugButton");
        _backButton      = GetNodeOrNull<Button>("VBoxContainer/BackButton");
        _sortToggleButton = GetNodeOrNull<Button>("VBoxContainer/SortToggleButton");
        ConfigureDebugPanel(
            GetNodeOrNull<Button>("VBoxContainer/DebugToggleButton"),
            GetNodeOrNull<Control>("VBoxContainer/DebugPanel"));

        _playButton.Pressed += OnPlayPressed;
        _passButton.Pressed += OnPassPressed;
        if (_copyDebugButton is not null) _copyDebugButton.Pressed += OnCopyDebugPressed;
        if (_saveDebugButton is not null) _saveDebugButton.Pressed += OnSaveDebugPressed;
        if (_backButton is not null)
            _backButton.Pressed += Exit;
        if (_sortToggleButton is not null)
        {
            _sortToggleButton.ToggleMode = true;
            _sortToggleButton.Text = "按花色排序";
            _sortToggleButton.Toggled += on =>
            {
                _sortBySuit = on;
                _selectedCardIndexes.Clear();
                UpdateDisplay();
            };
            ApplySecondaryButtonStyle(_sortToggleButton);
        }

        ApplyCommonGameLayoutStyle(
            _titleLabel,
            _statusLabel,
            GetNodeOrNull<HBoxContainer>("VBoxContainer/ButtonContainer"),
            _backButton);
        var trumpCard = GetNodeOrNull<PanelContainer>("VBoxContainer/InfoCards/TrumpCard");
        var scoreCard = GetNodeOrNull<PanelContainer>("VBoxContainer/InfoCards/ScoreCard");
        var trickCard = GetNodeOrNull<PanelContainer>("VBoxContainer/InfoCards/TrickCard");
        if (trumpCard is not null) ApplyInfoCardStyle(trumpCard, _trumpLabel);
        if (scoreCard is not null) ApplyInfoCardStyle(scoreCard, _teamPointsLabel);
        if (trickCard is not null) ApplyInfoCardStyle(trickCard, _trickLabel);
        _oppHandsLabel?.AddThemeColorOverride("font_color", new Color("#d7c4a0"));
        if (_phaseHintLabel is not null)
        {
            _phaseHintLabel.AddThemeColorOverride("font_color", new Color("#ddc89f"));
            _phaseHintLabel.AddThemeFontSizeOverride("font_size", 14);
        }

        if (_titleLabel is not null)
            _titleLabel.Text = $"升级  难度:{_difficulty}  日志:{_logFileName}";

        RunAutoTurns();
        UpdateDisplay();
    }

    public override void _ExitTree()
    {
        MatchLogger.EndSession("SceneExit");
    }

    // ─── auto-turn loop ───────────────────────────────────────────────────────

    private bool IsHumanTurn()
    {
        var state = _shengJiModule.InternalState;
        return !state.IsFinished && state.ActiveSeat == HumanSeat;
    }

    private void RunAutoTurns()
    {
        int guard = 0;
        while (guard++ < 300)
        {
            var state = _shengJiModule.InternalState;
            if (state.IsFinished || state.ActiveSeat == HumanSeat) return;

            int prevTrick = state.TrickNumber;
            int prevTeam0 = state.TeamPoints[0];
            int prevTeam1 = state.TeamPoints[1];
            var prevPhase = state.Phase;
            int seat = state.ActiveSeat;
            int seed = _matchSeed ^ (state.TurnNumber * 997 + seat);
            var action = _ai.Decide(state, seat, seed);
            bool ok = _shengJiModule.ApplyAction(action);
            string desc = DescribeAction(action, state);
            MatchLogger.Log($"AI S{seat} {desc} accepted={ok}");
            if (ok)
            {
                AddHistory($"S{seat}(AI): {desc}");
                RecordStateProgress(prevPhase, prevTrick, prevTeam0, prevTeam1, _shengJiModule.InternalState);
            }
            if (!ok) return; // stuck — give up to avoid infinite loop
        }
    }

    // ─── button handlers ──────────────────────────────────────────────────────

    private void OnPlayPressed()
    {
        if (!IsHumanTurn()) return;

        var state = _shengJiModule.InternalState;
        bool ok = state.Phase switch
        {
            ShengJiPhase.TrumpDeclaration => HandleDeclareTrump(state),
            ShengJiPhase.KittyExchange    => HandleKittyExchange(state),
            ShengJiPhase.Playing          => HandlePlay(state),
            _ => false
        };
        MatchLogger.Log($"HUMAN S0 phase={state.Phase} accepted={ok}");
        if (!ok) return;

        _selectedCardIndexes.Clear();
        RunAutoTurns();
        UpdateDisplay();
        CheckAndShowResult();
    }

    private void OnPassPressed()
    {
        if (!IsHumanTurn()) return;
        var state = _shengJiModule.InternalState;
        if (state.Phase != ShengJiPhase.TrumpDeclaration) return;

        int prevTrick = state.TrickNumber;
        int prevTeam0 = state.TeamPoints[0];
        int prevTeam1 = state.TeamPoints[1];
        var prevPhase = state.Phase;
        bool ok = _shengJiModule.ApplyAction(new GameAction
        {
            ActionType = "PassDeclaration",
            ActorSeat  = HumanSeat
        });
        MatchLogger.Log($"HUMAN S0 PassDeclaration accepted={ok}");
        if (ok)
        {
            AddHistory("S0(人): 放弃亮主");
            RecordStateProgress(prevPhase, prevTrick, prevTeam0, prevTeam1, _shengJiModule.InternalState);
        }

        _selectedCardIndexes.Clear();
        RunAutoTurns();
        UpdateDisplay();
        CheckAndShowResult();
    }

    private void OnCopyDebugPressed()
    {
        CopyDebugSummaryToClipboard("升级", BuildDebugSummaryText());
        MatchLogger.Log("DEBUG SUMMARY copied to clipboard");
        AddHistory("已复制调试摘要");
        UpdateDisplay();
    }

    private void OnSaveDebugPressed()
    {
        string path = SaveDebugSummaryToFile("ShengJi", BuildDebugSummaryText());
        MatchLogger.Log($"DEBUG SUMMARY saved path={path}");
        AddHistory($"已导出摘要 {Path.GetFileName(path)}");
        UpdateDisplay();
    }

    private void CheckAndShowResult()
    {
        if (!_shengJiModule.InternalState.IsFinished) return;
        var result = _shengJiModule.JudgeResult();
        int winnerTeam = result.SeatScores.FirstOrDefault(kv => kv.Value > 0).Key % 2;
        var state = _shengJiModule.InternalState;
        MatchLogger.Log($"RESULT finished=true winnerTeam={winnerTeam} TeamA={state.TeamPoints[0]} TeamB={state.TeamPoints[1]}");
        ShowResult(FormatTeam(winnerTeam));
    }

    // ─── action builders ──────────────────────────────────────────────────────

    private bool HandleDeclareTrump(ShengJiState state)
    {
        int prevPhase = (int)state.Phase;
        var hand      = state.Hands[HumanSeat];
        int levelRank = state.Trump.LevelRank;

        // Find level-rank cards that could be used for declaration
        var levelCards = hand
            .Where(c => c.Rank == levelRank && !c.IsJoker)
            .ToList();

        if (levelCards.Count == 0)
        {
            // Nothing to declare — treat Play as Pass
            int prevTrick = state.TrickNumber;
            int prevTeam0 = state.TeamPoints[0];
            int prevTeam1 = state.TeamPoints[1];
            bool passOk = _shengJiModule.ApplyAction(new GameAction
            {
                ActionType = "PassDeclaration",
                ActorSeat  = HumanSeat
            });
            if (passOk) AddHistory("S0(人): 无牌可亮主,放弃");
            if (passOk) RecordStateProgress((ShengJiPhase)prevPhase, prevTrick, prevTeam0, prevTeam1, _shengJiModule.InternalState);
            return passOk;
        }

        // Pick the most-common suit; pair trumps single
        var bySuit   = levelCards.GroupBy(c => c.Suit).OrderByDescending(g => g.Count()).First();
        var suit     = bySuit.Key;
        int strength = bySuit.Count() >= 2 ? 2 : 1;

        if (strength <= state.DeclaredStrength)
        {
            // Can't beat the existing declaration — pass
            int prevTrick = state.TrickNumber;
            int prevTeam0 = state.TeamPoints[0];
            int prevTeam1 = state.TeamPoints[1];
            bool passOk = _shengJiModule.ApplyAction(new GameAction
            {
                ActionType = "PassDeclaration",
                ActorSeat  = HumanSeat
            });
            if (passOk) AddHistory("S0(人): 不可超越现有亮主,放弃");
            if (passOk) RecordStateProgress((ShengJiPhase)prevPhase, prevTrick, prevTeam0, prevTeam1, _shengJiModule.InternalState);
            return passOk;
        }

        int prevTrick2 = state.TrickNumber;
        int prevTeam02 = state.TeamPoints[0];
        int prevTeam12 = state.TeamPoints[1];
        bool ok = _shengJiModule.ApplyAction(new GameAction
        {
            ActionType = "DeclareTrump",
            ActorSeat  = HumanSeat,
            Payload    = new Dictionary<string, object>
            {
                ["Suit"]     = (int)suit,
                ["Strength"] = strength
            }
        });
        if (ok) AddHistory($"S0(人): 亮主 {suit} x{strength}");
        if (ok) RecordStateProgress((ShengJiPhase)prevPhase, prevTrick2, prevTeam02, prevTeam12, _shengJiModule.InternalState);
        return ok;
    }

    private bool HandleKittyExchange(ShengJiState state)
    {
        if (state.ZhuangSeat != HumanSeat) return false;
        int prevTrick = state.TrickNumber;
        int prevTeam0 = state.TeamPoints[0];
        int prevTeam1 = state.TeamPoints[1];
        var prevPhase = state.Phase;

        // Combined hand+kitty list mirrors what's shown in the HandGrid
        var fullHand = state.Hands[HumanSeat].Concat(state.Kitty).ToList();

        List<ShengJiCard> discard;
        if (_selectedCardIndexes.Count == 8)
        {
            discard = _selectedCardIndexes
                .Where(i => i >= 0 && i < _displayToHandIndex.Count)
                .Select(i => _displayToHandIndex[i])
                .Where(origIdx => origIdx < fullHand.Count)
                .Select(origIdx => fullHand[origIdx])
                .ToList();
        }
        else
        {
            // Auto-select 8 cheapest cards to discard
            discard = fullHand
                .OrderBy(c => state.Trump.IsTrump(c) ? 1 : 0)
                .ThenBy(c => c.PointValue)
                .ThenBy(c => c.Rank)
                .Take(8)
                .ToList();
        }

        bool kittyOk = _shengJiModule.ApplyAction(new GameAction
        {
            ActionType = "ExchangeKitty",
            ActorSeat  = HumanSeat,
            Payload    = new Dictionary<string, object> { ["Cards"] = discard }
        });
        if (kittyOk) AddHistory($"S0(人): 扎底 {string.Join(" ", discard.Select(FormatCard))}");
        if (kittyOk) RecordStateProgress(prevPhase, prevTrick, prevTeam0, prevTeam1, _shengJiModule.InternalState);
        return kittyOk;
    }

    private bool HandlePlay(ShengJiState state)
    {
        if (state.ActiveSeat != HumanSeat) return false;
        int prevTrick = state.TrickNumber;
        int prevTeam0 = state.TeamPoints[0];
        int prevTeam1 = state.TeamPoints[1];
        var prevPhase = state.Phase;

        var hand = state.Hands[HumanSeat];

        List<ShengJiCard> cards;
        if (_selectedCardIndexes.Count > 0)
        {
            cards = _selectedCardIndexes
                .Where(i => i >= 0 && i < _displayToHandIndex.Count)
                .Select(i => _displayToHandIndex[i])
                .Where(origIdx => origIdx < hand.Count)
                .Select(origIdx => hand[origIdx])
                .ToList();
        }
        else
        {
            // Auto-play single lowest non-trump (or lowest trump if no other option)
            var nonTrump = hand.Where(c => !state.Trump.IsTrump(c))
                               .OrderBy(c => c.Rank).ToList();
            var chosen = nonTrump.Count > 0
                ? nonTrump[0]
                : hand.OrderBy(c => state.Trump.GetOrderInSuit(c)).First();
            cards = new List<ShengJiCard> { chosen };
        }

        bool playOk = _shengJiModule.ApplyAction(new GameAction
        {
            ActionType = "Play",
            ActorSeat  = HumanSeat,
            Payload    = new Dictionary<string, object> { ["Cards"] = cards }
        });
        if (playOk) AddHistory($"S0(人): 出牌 {string.Join(" ", cards.Select(FormatCard))}");
        if (playOk) RecordStateProgress(prevPhase, prevTrick, prevTeam0, prevTeam1, _shengJiModule.InternalState);
        return playOk;
    }

    // ─── display update ───────────────────────────────────────────────────────

    private void UpdateDisplay()
    {
        var state = _shengJiModule.InternalState;

        // Status
        if (_statusLabel is not null)
        {
            string phaseStr = state.Phase switch
            {
                ShengJiPhase.TrumpDeclaration => "亮主阶段",
                ShengJiPhase.KittyExchange    => "扣底阶段",
                ShengJiPhase.Playing          => $"出牌阶段  第 {state.TrickNumber + 1} / 25 墩",
                ShengJiPhase.Finished         => "游戏结束",
                _ => state.Phase.ToString()
            };
            string activeStr = state.IsFinished
                ? ""
                : $" | 轮到 {FormatSeat(state.ActiveSeat)}{(state.ActiveSeat == HumanSeat ? "(你)" : "(AI)")}";
            _statusLabel.Text = phaseStr + activeStr;
        }

        if (_phaseHintLabel is not null)
        {
            _phaseHintLabel.Text = state.Phase switch
            {
                ShengJiPhase.TrumpDeclaration => "提示: 可亮主或放弃亮主。若无合适级牌可直接放弃。",
                ShengJiPhase.KittyExchange when state.ZhuangSeat == HumanSeat =>
                    $"提示: 需扣底 8 张，当前已选 {_selectedCardIndexes.Count}/8 张。",
                ShengJiPhase.KittyExchange => "提示: 等待主家扣底完成。",
                ShengJiPhase.Playing when state.ActiveSeat == HumanSeat =>
                    _selectedCardIndexes.Count > 0
                        ? $"提示: 已选 {_selectedCardIndexes.Count} 张，可直接出牌。"
                        : "提示: 未选牌时将自动出最保守的单牌。",
                ShengJiPhase.Playing => "提示: 等待其他玩家出牌。",
                ShengJiPhase.Finished => "提示: 对局已结束，可返回大厅开始下一局。",
                _ => "提示: 准备中"
            };
        }

        // Trump
        if (_trumpLabel is not null)
        {
            string suitStr = state.Trump.TrumpSuit switch
            {
                ShengJiSuit.Spade   => "♠",
                ShengJiSuit.Heart   => "♥",
                ShengJiSuit.Club    => "♣",
                ShengJiSuit.Diamond => "♦",
                _ => "未定"
            };
            string rankStr = RankText(state.Trump.LevelRank);
            _trumpLabel.Text = $"主 {suitStr} 级 {rankStr}\n主家 {FormatSeat(state.ZhuangSeat)} 强度 {state.DeclaredStrength}";
        }

        // Team points
        if (_teamPointsLabel is not null)
            _teamPointsLabel.Text =
                $"一队 {state.TeamPoints[0]} 分\n二队 {state.TeamPoints[1]} 分";

        // Current trick
        if (_trickLabel is not null)
        {
            int playedCount = state.CurrentTrick.Count(p => p is not null);
            _trickLabel.Text =
                $"当前第 {state.TrickNumber + 1} 墩\n" +
                $"已出牌 {playedCount}/4";
        }

        // Opponent hand counts
        if (_oppHandsLabel is not null)
        {
            var counts = Enumerable.Range(1, 3)
                .Select(i => $"{FormatSeat(i)}: {state.Hands[i]?.Count ?? 0}张");
            _oppHandsLabel.Text = "对手手牌: " + string.Join("  ", counts);
        }

        RebuildHandGrid(state);
        UpdateButtons(state);
        UpdateDebugPanel(state);
    }

    // ─── hand grid ────────────────────────────────────────────────────────────

    private void RebuildHandGrid(ShengJiState state)
    {
        if (_handGrid is null) return;

        foreach (Node child in _handGrid.GetChildren())
            child.QueueFree();

        bool isKittyExchange = state.Phase == ShengJiPhase.KittyExchange
                               && state.ZhuangSeat == HumanSeat;
        bool isActivePlay    = state.Phase == ShengJiPhase.Playing
                               && state.ActiveSeat == HumanSeat;
        bool canSelect       = isKittyExchange || isActivePlay;

        // During kitty exchange show hand + kitty combined; otherwise just hand
        var sourceCards = (isKittyExchange
            ? state.Hands[HumanSeat].Concat(state.Kitty)
            : (IEnumerable<ShengJiCard>)(state.Hands[HumanSeat] ?? new List<ShengJiCard>()))
            .ToList();

        // Build display-to-source index mapping (sorted or identity)
        _displayToHandIndex.Clear();
        var orderedPairs = sourceCards.Select((c, i) => (c, i)).ToList();
        if (_sortBySuit)
            orderedPairs = orderedPairs
                .OrderBy(x => GetSuitGroupKey(x.c, state.Trump))
                .ThenByDescending(x => x.c.Rank)
                .ToList();
        foreach (var (_, origIdx) in orderedPairs)
            _displayToHandIndex.Add(origIdx);

        int displayIdx = 0;
        const float cardWidth = 62f;
        const float cardHeight = 42f;
        const float spacing = 44f;
        const float rowGap = 46f;
        const float selectedLift = 8f;
        const int maxCols = 12;

        foreach (var (card, _) in orderedPairs)
        {
            int capturedIdx = displayIdx;
            bool selected   = _selectedCardIndexes.Contains(capturedIdx);
            int row = displayIdx / maxCols;
            int col = displayIdx % maxCols;
            float x = 8f + col * spacing;
            float y = 8f + row * rowGap - (selected ? selectedLift : 0f);
            var btn = new Button
            {
                Text              = selected ? $"▲{FormatCard(card)}" : FormatCard(card),
                Disabled          = !canSelect,
                CustomMinimumSize = new Vector2(cardWidth, cardHeight),
                ToggleMode        = true,
                ButtonPressed     = selected
            };
            btn.Position = new Vector2(x, y);
            btn.Size = new Vector2(cardWidth, cardHeight);
            btn.ZIndex = selected ? 200 + displayIdx : displayIdx;
            if (selected)
            {
                btn.AddThemeColorOverride("font_color", new Color("#fff4d6"));
                btn.AddThemeStyleboxOverride("normal", BuildHandCardStyle("#724e30", "#e5c089"));
                btn.AddThemeStyleboxOverride("pressed", BuildHandCardStyle("#5f4028", "#d9b47f"));
            }
            else
            {
                btn.AddThemeColorOverride("font_color", new Color("#372515"));
                btn.AddThemeStyleboxOverride("normal", BuildHandCardStyle("#f2e7d2", "#c09b68"));
                btn.AddThemeStyleboxOverride("pressed", BuildHandCardStyle("#e8dbc2", "#b28d5d"));
            }
            btn.Pressed += () => ToggleCard(capturedIdx, state);
            _handGrid.AddChild(btn);
            displayIdx++;
        }

        int totalRows = Mathf.CeilToInt(orderedPairs.Count / (float)maxCols);
        float minHeight = 16f + (Mathf.Max(1, totalRows) * rowGap);
        _handGrid.CustomMinimumSize = new Vector2(0, Mathf.Max(96f, minHeight));
    }

    private static int GetSuitGroupKey(ShengJiCard c, TrumpContext trump)
    {
        if (trump.IsTrump(c)) return 0;  // jokers + level cards + trump suit all together
        return c.Suit switch
        {
            ShengJiSuit.Spade   => 1,
            ShengJiSuit.Heart   => 2,
            ShengJiSuit.Club    => 3,
            ShengJiSuit.Diamond => 4,
            _                   => 5
        };
    }

    private void ToggleCard(int idx, ShengJiState state)
    {
        if (_selectedCardIndexes.Contains(idx))
            _selectedCardIndexes.Remove(idx);
        else
            _selectedCardIndexes.Add(idx);

        // Refresh the hand grid in-place without a full UpdateDisplay
        RebuildHandGrid(state);
    }

    private static StyleBoxFlat BuildHandCardStyle(string fillColorHex, string borderColorHex)
    {
        return new StyleBoxFlat
        {
            BgColor = new Color(fillColorHex),
            BorderColor = new Color(borderColorHex),
            BorderWidthBottom = 2,
            BorderWidthTop = 2,
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            CornerRadiusTopLeft = 5,
            CornerRadiusTopRight = 5,
            CornerRadiusBottomLeft = 5,
            CornerRadiusBottomRight = 5,
            ContentMarginLeft = 4,
            ContentMarginRight = 4,
            ContentMarginTop = 3,
            ContentMarginBottom = 3
        };
    }

    // ─── button state ─────────────────────────────────────────────────────────

    private void UpdateButtons(ShengJiState state)
    {
        if (_playButton is null || _passButton is null) return;

        bool isHumanActive = !state.IsFinished && state.ActiveSeat == HumanSeat;
        bool isZhuangHuman = state.ZhuangSeat == HumanSeat;

        switch (state.Phase)
        {
            case ShengJiPhase.TrumpDeclaration:
                _passButton.Visible  = true;
                _passButton.Text     = "放弃亮主";
                _passButton.Disabled = !isHumanActive;
                _playButton.Text     = "亮主";
                _playButton.Disabled = !isHumanActive;
                break;

            case ShengJiPhase.KittyExchange:
                _passButton.Visible  = false;
                _playButton.Text     = _selectedCardIndexes.Count == 8
                    ? "确认扣底"
                    : "自动扣底";
                _playButton.Disabled = !isZhuangHuman || state.IsFinished;
                break;

            case ShengJiPhase.Playing:
                _passButton.Visible  = false;
                _playButton.Text     = _selectedCardIndexes.Count > 0
                    ? "出选中牌"
                    : "自动出牌";
                _playButton.Disabled = !isHumanActive;
                break;

            default:
                _passButton.Visible  = false;
                _playButton.Disabled = true;
                break;
        }
    }


    // --- history helpers ---

    private void AddHistory(string entry)
    {
        _gameHistory.Add(entry);
        if (_gameHistory.Count > 30) _gameHistory.RemoveAt(0);
        if (_historyLabel is not null)
            _historyLabel.Text = "操作历史（最近12条）:\n" + string.Join("\n", Enumerable.Reverse(_gameHistory).Take(12));
    }

    private void RecordStateProgress(ShengJiPhase previousPhase, int previousTrick, int previousTeam0, int previousTeam1, ShengJiState state)
    {
        if (state.Phase != previousPhase)
        {
            AddHistory($"阶段切换: {FormatPhase(previousPhase)} → {FormatPhase(state.Phase)}");
            if (state.Phase == ShengJiPhase.KittyExchange)
                AddHistory($"主家确定: {FormatSeat(state.ZhuangSeat)}  进入扣底");
            else if (state.Phase == ShengJiPhase.Playing)
                AddHistory($"开始出牌: {FormatSeat(state.LeadSeat)} 先手");
            else if (state.Phase == ShengJiPhase.Finished)
                AddHistory($"对局结束: {FormatTeam(state.WinnerTeam)} 获胜");
        }

        if (state.TrickNumber > previousTrick)
        {
            int winnerSeat = state.LeadSeat;
            int gainedPoints = winnerSeat % 2 == 0
                ? state.TeamPoints[0] - previousTeam0
                : state.TeamPoints[1] - previousTeam1;
            AddHistory($"第{previousTrick + 1}墩结束: {FormatSeat(winnerSeat)} 赢墩, 本墩{gainedPoints}分");
        }
    }

    private void UpdateDebugPanel(ShengJiState state)
    {
        if (_debugLabel is null) return;

        _debugLabel.Text =
            $"调试信息:\n" +
            $"Seed: {_matchSeed}  难度: {_difficulty}\n" +
            $"日志文件: {_logFileName}\n" +
            $"阶段: {FormatPhase(state.Phase)}  当前行动: {FormatSeat(state.ActiveSeat)}\n" +
            $"领出: {FormatSeat(state.LeadSeat)}  主家: {FormatSeat(state.ZhuangSeat)}  主队: {FormatTeam(state.ZhuangTeam)}\n" +
            $"手牌数: 你{state.Hands[0]?.Count ?? 0} / S1 {state.Hands[1]?.Count ?? 0} / S2 {state.Hands[2]?.Count ?? 0} / S3 {state.Hands[3]?.Count ?? 0}\n" +
            $"底牌: {state.Kitty.Count} 张  已选中: {_selectedCardIndexes.Count} 张";
    }

    private static string FormatPhase(ShengJiPhase phase) => phase switch
    {
        ShengJiPhase.Init => "初始化",
        ShengJiPhase.TrumpDeclaration => "亮主阶段",
        ShengJiPhase.KittyExchange => "扣底阶段",
        ShengJiPhase.Playing => "出牌阶段",
        ShengJiPhase.Finished => "已结束",
        _ => phase.ToString()
    };

    private static string FormatSeat(int seat) => $"S{seat}";

    private static string FormatTeam(int team) => team switch
    {
        0 => "一队（S0+S2）",
        1 => "二队（S1+S3）",
        _ => "未知队伍"
    };

    private static string DescribeAction(GameAction action, ShengJiState state)
    {
        string suitStr = "无主";
        string strStr  = "0";
        if (action.Payload.TryGetValue("Suit",     out var so) && so is int si)  suitStr = FormatSuit((ShengJiSuit)si);
        if (action.Payload.TryGetValue("Strength", out var st) && st is int sti) strStr  = sti.ToString();
        return action.ActionType switch
        {
            "DeclareTrump"    => $"亮主 {suitStr} x{strStr}",
            "PassDeclaration" => "放弃亮主",
            "ExchangeKitty"   => action.Payload.TryGetValue("Cards", out var kc) && kc is List<ShengJiCard> kl
                ? $"扣底 {string.Join(" ", kl.Select(FormatCard))}" : "扣底",
            "Play"            => action.Payload.TryGetValue("Cards", out var pc) && pc is List<ShengJiCard> pl
                ? $"出牌 {string.Join(" ", pl.Select(FormatCard))}" : "出牌",
            _                 => action.ActionType
        };
    }

    // --- formatting helpers ---

    private static string FormatCard(ShengJiCard card)
    {
        if (card.IsSmallJoker) return "小王";
        if (card.IsBigJoker)   return "大王";
        string suit = card.Suit switch
        {
            ShengJiSuit.Spade   => "♠",
            ShengJiSuit.Heart   => "♥",
            ShengJiSuit.Club    => "♣",
            ShengJiSuit.Diamond => "♦",
            _ => "?"
        };
        return $"{suit}{RankText(card.Rank)}";
    }

    private static string RankText(int rank) => rank switch
    {
        11 => "J", 12 => "Q", 13 => "K", 14 => "A",
        _ => rank.ToString()
    };

    private static string FormatSuit(ShengJiSuit suit) => suit switch
    {
        ShengJiSuit.Spade => "♠",
        ShengJiSuit.Heart => "♥",
        ShengJiSuit.Club => "♣",
        ShengJiSuit.Diamond => "♦",
        _ => "无主"
    };

    private string BuildDebugSummaryText()
    {
        var state = _shengJiModule.InternalState;
        string currentTrick = string.Join(" | ", Enumerable.Range(0, 4).Select(i =>
        {
            var play = state.CurrentTrick[i];
            string cards = play is null ? "-" : string.Join(" ", play.Cards.Select(FormatCard));
            return $"{FormatSeat(i)}:{cards}";
        }));

        return
            $"游戏: 升级\n" +
            $"Seed: {_matchSeed}\n" +
            $"难度: {_difficulty}\n" +
            $"日志文件: {_logFileName}\n" +
            $"阶段: {FormatPhase(state.Phase)}\n" +
            $"当前行动: {FormatSeat(state.ActiveSeat)}\n" +
            $"领出: {FormatSeat(state.LeadSeat)}\n" +
            $"主家: {FormatSeat(state.ZhuangSeat)}\n" +
            $"主队: {FormatTeam(state.ZhuangTeam)}\n" +
            $"得分: 一队 {state.TeamPoints[0]} / 二队 {state.TeamPoints[1]}\n" +
            $"手牌数: 你{state.Hands[0]?.Count ?? 0}, S1 {state.Hands[1]?.Count ?? 0}, S2 {state.Hands[2]?.Count ?? 0}, S3 {state.Hands[3]?.Count ?? 0}\n" +
            $"当前墩: {currentTrick}\n" +
            $"已选牌数: {_selectedCardIndexes.Count}\n" +
            $"最近历史:\n{string.Join("\n", Enumerable.Reverse(_gameHistory).Take(12))}";
    }
}
