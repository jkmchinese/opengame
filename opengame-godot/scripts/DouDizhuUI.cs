using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenGame.AI.DouDizhu;
using OpenGame.Core.Models;
using OpenGame.GameModules.DouDizhu;

namespace OpenGame.Godot;

public partial class DouDizhuUI : GameUIBase
{
	private const int HumanSeat = 0;
	private const int DefaultSeed = 42;

	private readonly List<string>[] _seatHistories = { new(), new(), new() };
	private readonly HashSet<int> _selectedCardIndexes = new();

	private Label? _statusLabel;
	private Label? _debugLabel;
	private Label? _tableLabel;
	private Label? _titleLabel;
	private Label? _seat0HistoryLabel;
	private Label? _seat1HistoryLabel;
	private Label? _seat2HistoryLabel;
	private Label? _seat0HandLabel;
	private Label? _seat1HandLabel;
	private Label? _seat2HandLabel;
	private Button? _bidButton;
	private Button? _playButton;
	private Button? _passButton;
	private Button? _copyDebugButton;
	private Button? _saveDebugButton;
	private Button? _backButton;
	private GridContainer? _handGrid;
	private DouDizhuModule? _douDizhuModule;
	private int _matchSeed = DefaultSeed;
	private DifficultyLevel _difficulty = DifficultyLevel.Easy;
	private System.Func<DouDizhuState, int, int, GameAction>? _aiDecide;
	private string _lastAiDecision = "(none yet)";
	private string _logFileName = "(none)";
	private bool _resultLogged;

	protected override void OnGameReady()
	{
		var bootstrap = GetNodeOrNull<BootstrapManager>("/root/BootstrapManager");
		var session = bootstrap?.GetSession() ?? GameSession.Current;

		_difficulty = session.Difficulty;
		_matchSeed = session.Seed;

		_douDizhuModule = new DouDizhuModule();
		_douDizhuModule.Init(_difficulty);
		_douDizhuModule.StartMatch(_matchSeed);
		_resultLogged = false;

		MatchLogger.StartSession("DouDizhu", _difficulty, _matchSeed);
		_logFileName = Path.GetFileName(MatchLogger.CurrentLogPath);
		MatchLogger.Log($"Scene ready. HumanSeat={HumanSeat}");

		_aiDecide = _difficulty switch
		{
			DifficultyLevel.Normal => new DouDizhuNormalAi().DecideWithState,
			DifficultyLevel.Hard => new DouDizhuHardAi().DecideWithState,
			_ => new DouDizhuEasyAi().DecideWithState
		};

		_titleLabel = GetNodeOrNull<Label>("VBoxContainer/TitleLabel");
		_statusLabel = GetNode<Label>("VBoxContainer/StatusLabel");
		_debugLabel = GetNodeOrNull<Label>("VBoxContainer/DebugLabel");
		_tableLabel = GetNode<Label>("VBoxContainer/TableLabel");
		_seat0HistoryLabel = GetNode<Label>("VBoxContainer/Seat0HistoryLabel");
		_seat1HistoryLabel = GetNode<Label>("VBoxContainer/Seat1HistoryLabel");
		_seat2HistoryLabel = GetNode<Label>("VBoxContainer/Seat2HistoryLabel");
		_seat0HandLabel = GetNode<Label>("VBoxContainer/Seat0HandLabel");
		_seat1HandLabel = GetNode<Label>("VBoxContainer/Seat1HandLabel");
		_seat2HandLabel = GetNode<Label>("VBoxContainer/Seat2HandLabel");
		_handGrid = GetNode<GridContainer>("VBoxContainer/HandGrid");
		_bidButton = GetNode<Button>("VBoxContainer/ButtonContainer/BidButton");
		_playButton = GetNode<Button>("VBoxContainer/ButtonContainer/PlayButton");
		_passButton = GetNode<Button>("VBoxContainer/ButtonContainer/PassButton");
		_copyDebugButton = GetNodeOrNull<Button>("VBoxContainer/DebugButtonContainer/CopyDebugButton");
		_saveDebugButton = GetNodeOrNull<Button>("VBoxContainer/DebugButtonContainer/SaveDebugButton");
		_backButton = GetNodeOrNull<Button>("VBoxContainer/BackButton");

		_bidButton.Pressed += OnBidPressed;
		_playButton.Pressed += OnPlayPressed;
		_passButton.Pressed += OnPassPressed;
		if (_copyDebugButton is not null) _copyDebugButton.Pressed += OnCopyDebugPressed;
		if (_saveDebugButton is not null) _saveDebugButton.Pressed += OnSaveDebugPressed;
		if (_backButton is not null)
		{
			_backButton.Pressed += Exit;
		}

		if (_titleLabel is not null)
		{
			_titleLabel.Text = $"斗地主  难度:{_difficulty}  日志:{_logFileName}";
		}

		RunAutoTurns();
		UpdateDisplay("对局开始");
	}

	public override void _ExitTree()
	{
		MatchLogger.EndSession("SceneExit");
	}

	private void OnBidPressed()
	{
		if (_douDizhuModule is null) return;

		var state = _douDizhuModule.GetState();
		if (state.Phase != "Bidding" || state.ActiveSeat != HumanSeat)
		{
			UpdateDisplay("当前不是你的叫分回合");
			return;
		}

		bool accepted = _douDizhuModule.ApplyAction(new GameAction
		{
			ActionType = "CallScore",
			ActorSeat = HumanSeat,
			Payload = new Dictionary<string, object>
			{
				["Score"] = 3
			}
		});

		RecordHistory(HumanSeat, accepted ? "叫分 3" : "叫分 3 被拒绝");
		MatchLogger.Log($"USER seat={HumanSeat} action=CallScore(3) accepted={accepted}");
		RunAutoTurns();
		UpdateDisplay($"叫分 3 {(accepted ? "成功" : "失败")}");
	}

	private void OnPlayPressed()
	{
		if (_douDizhuModule is null) return;

		var state = _douDizhuModule.GetState();
		if (state.Phase != "Playing" || state.ActiveSeat != HumanSeat)
		{
			UpdateDisplay("当前不是你的出牌回合");
			return;
		}

		var cards = ChooseSelectedCards();
		if (cards.Count == 0)
		{
			var humanAuto = BuildAiAction(HumanSeat);
			if (humanAuto.ActionType == "Play" && humanAuto.Payload.TryGetValue("Cards", out var rawCards) && rawCards is List<Card> aiCards)
			{
				cards = aiCards;
			}
		}

		bool accepted;

		if (cards.Count == 0)
		{
			accepted = _douDizhuModule.ApplyAction(new GameAction
			{
				ActionType = "Pass",
				ActorSeat = HumanSeat,
				Payload = new Dictionary<string, object>()
			});
			RecordHistory(HumanSeat, accepted ? "不出" : "不出被拒绝");
			MatchLogger.Log($"USER seat={HumanSeat} action=Pass accepted={accepted}");
			RunAutoTurns();
			UpdateDisplay($"转为不出 {(accepted ? "成功" : "失败")}");
			return;
		}

		accepted = _douDizhuModule.ApplyAction(new GameAction
		{
			ActionType = "Play",
			ActorSeat = HumanSeat,
			Payload = new Dictionary<string, object> { ["Cards"] = cards }
		});

		RecordHistory(HumanSeat, accepted ? $"出牌 {string.Join(" ", cards)}" : "出牌被拒绝");
		MatchLogger.Log($"USER seat={HumanSeat} action=Play cards={string.Join(" ", cards)} accepted={accepted}");
		_selectedCardIndexes.Clear();
		RunAutoTurns();
		UpdateDisplay($"出牌 {string.Join(" ", cards)} {(accepted ? "成功" : "失败")}");
	}

	private void OnPassPressed()
	{
		if (_douDizhuModule is null) return;

		var state = _douDizhuModule.GetState();
		if (state.Phase != "Playing" || state.ActiveSeat != HumanSeat)
		{
			UpdateDisplay("当前不是你的出牌回合");
			return;
		}

		bool accepted = _douDizhuModule.ApplyAction(new GameAction
		{
			ActionType = "Pass",
			ActorSeat = HumanSeat,
			Payload = new Dictionary<string, object>()
		});

		RecordHistory(HumanSeat, accepted ? "不出" : "不出被拒绝");
		MatchLogger.Log($"USER seat={HumanSeat} action=Pass accepted={accepted}");
		RunAutoTurns();
		UpdateDisplay($"不出 {(accepted ? "成功" : "失败")}");
	}

	private void UpdateDisplay(string? actionMessage = null)
	{
		if (_douDizhuModule is null || _statusLabel is null) return;

		var state = _douDizhuModule.GetState();
		string table = string.Join(" ", _douDizhuModule.GetTableCards());
		int landlord = TryGetInt(state.Data, "LandlordSeat", -1);
		string handCounts = TryGetCounts(state.Data, "HandCounts");
		string extra = actionMessage is null ? string.Empty : $"\n最近动作: {actionMessage}";
		bool yourTurn = state.ActiveSeat == HumanSeat;

		_statusLabel.Text =
			$"阶段: {FormatPhase(state.Phase)}\n" +
			$"回合数: {state.TurnNumber}  当前行动: {FormatSeat(state.ActiveSeat)}{(yourTurn ? "（你）" : "（AI）")}\n" +
			$"地主: {FormatLandlord(landlord)}\n" +
			$"手牌数: {FormatHandCounts(handCounts)}{extra}";

		UpdateDebugPanel(state, landlord, handCounts, actionMessage);

		if (state.Phase == "Finished" && !_resultLogged)
		{
			var result = _douDizhuModule.JudgeResult();
			MatchLogger.Log($"RESULT finished={result.IsFinished} winner={result.WinnerSeat} type={result.ResultType}");
			if (result.WinnerSeat.HasValue)
			{
				RecordHistory(result.WinnerSeat.Value, $"胜利 ({FormatResultType(result.ResultType)})");
			}
			else
			{
				RecordHistory(HumanSeat, $"对局结束 ({FormatResultType(result.ResultType)})");
			}
			_resultLogged = true;
		}

		if (_tableLabel is not null)
		{
			_tableLabel.Text = $"桌面牌组: {(string.IsNullOrWhiteSpace(table) ? "(空)" : table)}";
		}

		if (_seat0HandLabel is not null)
			_seat0HandLabel.Text = $"S0（你）手牌: {FormatCardsByRow(_douDizhuModule.GetSeatHand(0))}";
		if (_seat1HandLabel is not null)
			_seat1HandLabel.Text = $"S1（AI）手牌: {FormatCardsByRow(_douDizhuModule.GetSeatHand(1))}";
		if (_seat2HandLabel is not null)
			_seat2HandLabel.Text = $"S2（AI）手牌: {FormatCardsByRow(_douDizhuModule.GetSeatHand(2))}";

		if (_seat0HistoryLabel is not null)
			_seat0HistoryLabel.Text = $"S0（你）历史: {FormatHistory(_seatHistories[0])}";
		if (_seat1HistoryLabel is not null)
			_seat1HistoryLabel.Text = $"S1（AI）历史: {FormatHistory(_seatHistories[1])}";
		if (_seat2HistoryLabel is not null)
			_seat2HistoryLabel.Text = $"S2（AI）历史: {FormatHistory(_seatHistories[2])}";

		if (_titleLabel is not null)
		{
			_titleLabel.Text = state.Phase == "Finished"
				? $"斗地主  已结束  日志:{_logFileName}"
				: $"斗地主  难度:{_difficulty}  日志:{_logFileName}";
		}

		if (_bidButton is not null) _bidButton.Disabled = !(state.Phase == "Bidding" && yourTurn);
		if (_playButton is not null) _playButton.Disabled = !(state.Phase == "Playing" && yourTurn);
		if (_passButton is not null) _passButton.Disabled = !(state.Phase == "Playing" && yourTurn);

		RebuildHandGrid(state.Phase == "Playing" && yourTurn);
	}

	private void RunAutoTurns()
	{
		if (_douDizhuModule is null || _aiDecide is null) return;

		int guard = 0;
		while (guard++ < 200)
		{
			var state = _douDizhuModule.GetState();
			if (state.Phase == "Finished") return;
			if (state.ActiveSeat == HumanSeat) return;

			int seat = state.ActiveSeat;
			GameAction aiAction = BuildAiAction(seat);

			bool accepted = _douDizhuModule.ApplyAction(aiAction);
			if (!accepted)
			{
				MatchLogger.Log($"AI REJECTED seat={seat} action={DescribeAction(aiAction)}");
				return;
			}

			RecordHistory(seat, DescribeAction(aiAction));
		}
	}

	private GameAction BuildAiAction(int seat)
	{
		if (_douDizhuModule is null || _aiDecide is null)
		{
			return new GameAction { ActionType = "Pass", ActorSeat = seat, Payload = new Dictionary<string, object>() };
		}

		var state = _douDizhuModule.InternalState;
		int actionSeed = _matchSeed ^ ((_douDizhuModule.GetState().TurnNumber * 997) + seat);
		var action = _aiDecide(state, seat, actionSeed);

		var (tableType, tableRank) = HandClassifier.Classify(state.TableCards);
		_lastAiDecision =
			$"S{seat} {state.Phase} table={tableType}:{tableRank} -> {DescribeAction(action)}";
		MatchLogger.Log($"AI {_lastAiDecision}");

		return action;
	}

	private List<Card> ChooseSelectedCards()
	{
		if (_douDizhuModule is null) return new List<Card>();

		var hand = _douDizhuModule.GetSeatHand(HumanSeat).ToList();
		return _selectedCardIndexes
			.Where(index => index >= 0 && index < hand.Count)
			.OrderBy(index => index)
			.Select(index => hand[index])
			.ToList();
	}

	private void RebuildHandGrid(bool enabled)
	{
		if (_douDizhuModule is null || _handGrid is null) return;

		foreach (Node child in _handGrid.GetChildren())
		{
			child.QueueFree();
		}

		var hand = _douDizhuModule.GetSeatHand(HumanSeat).ToList();
		for (int index = 0; index < hand.Count; index++)
		{
			int capturedIndex = index;
			var button = new Button
			{
				Text = _selectedCardIndexes.Contains(index)
					? $"[{hand[index]}]"
					: hand[index].ToString(),
				Disabled = !enabled,
				CustomMinimumSize = new Vector2(64, 32),
				ToggleMode = true,
				ButtonPressed = _selectedCardIndexes.Contains(index)
			};

			button.Pressed += () => ToggleCardSelection(capturedIndex);
			_handGrid.AddChild(button);
		}
	}

	private void ToggleCardSelection(int index)
	{
		if (_selectedCardIndexes.Contains(index))
		{
			_selectedCardIndexes.Remove(index);
		}
		else
		{
			_selectedCardIndexes.Add(index);
		}

		UpdateDisplay("更新选牌");
	}

	private void OnCopyDebugPressed()
	{
		if (_douDizhuModule is null)
		{
			UpdateDisplay("复制摘要失败");
			return;
		}

		CopyDebugSummaryToClipboard("斗地主", BuildDebugSummaryText());
		MatchLogger.Log("DEBUG SUMMARY copied to clipboard");
		UpdateDisplay("已复制调试摘要到剪贴板");
	}

	private void OnSaveDebugPressed()
	{
		if (_douDizhuModule is null)
		{
			UpdateDisplay("导出摘要失败");
			return;
		}

		string path = SaveDebugSummaryToFile("DouDizhu", BuildDebugSummaryText());
		MatchLogger.Log($"DEBUG SUMMARY saved path={path}");
		UpdateDisplay($"已导出调试摘要: {Path.GetFileName(path)}");
	}

	private void RecordHistory(int seat, string entry)
	{
		if (seat < 0 || seat >= _seatHistories.Length) return;

		_seatHistories[seat].Add(entry);
		if (_seatHistories[seat].Count > 8)
		{
			_seatHistories[seat].RemoveAt(0);
		}
	}

	private static string DescribeAction(GameAction action)
	{
		if (action.ActionType == "CallScore")
		{
			int score = action.Payload.TryGetValue("Score", out var scoreObj) && scoreObj is int scoreInt
				? scoreInt
				: 0;
			return $"叫分 {score}";
		}

		if (action.ActionType == "Play" && action.Payload.TryGetValue("Cards", out var rawCards) && rawCards is List<Card> cards)
		{
			return $"出牌 {string.Join(" ", cards)}";
		}

		if (action.ActionType == "Pass")
		{
			return "不出";
		}

		return action.ActionType;
	}

	private static string FormatHistory(List<string> entries)
	{
		return entries.Count == 0 ? "(无)" : string.Join(" | ", entries);
	}

	private static string FormatCardsByRow(IReadOnlyList<Card> cards)
	{
		if (cards.Count == 0) return "(空)";

		var chunks = cards
			.Select((card, index) => new { card, index })
			.GroupBy(item => item.index / 8)
			.Select(group => string.Join(" ", group.Select(item => item.card.ToString())));

		return string.Join("\n", chunks);
	}

	private static int TryGetInt(Dictionary<string, object> data, string key, int fallback)
	{
		if (!data.TryGetValue(key, out var v)) return fallback;
		return v is int i ? i : fallback;
	}

	private static string TryGetCounts(Dictionary<string, object> data, string key)
	{
		if (!data.TryGetValue(key, out var v)) return "-";
		if (v is int[] arr) return string.Join("/", arr);
		return "-";
	}

	private void UpdateDebugPanel(GameSnapshot state, int landlord, string handCounts, string? actionMessage)
	{
		if (_debugLabel is null) return;

		var selectedCards = ChooseSelectedCards();
		string lastAction = string.IsNullOrWhiteSpace(actionMessage) ? "无" : actionMessage;
		string selectedText = selectedCards.Count == 0 ? "无" : string.Join(" ", selectedCards);

		_debugLabel.Text =
			$"调试信息:\n" +
			$"Seed: {_matchSeed}  难度: {_difficulty}\n" +
			$"日志文件: {_logFileName}\n" +
			$"阶段: {FormatPhase(state.Phase)}  当前行动: {FormatSeat(state.ActiveSeat)}\n" +
			$"地主: {FormatLandlord(landlord)}  手牌计数: {FormatHandCounts(handCounts)}\n" +
			$"AI 决策: {_lastAiDecision}\n" +
			$"已选手牌: {selectedText}\n" +
			$"最近动作: {lastAction}";
	}

	private string BuildDebugSummaryText()
	{
		if (_douDizhuModule is null) return "斗地主模块未初始化";

		var state = _douDizhuModule.GetState();
		int landlord = TryGetInt(state.Data, "LandlordSeat", -1);
		string handCounts = TryGetCounts(state.Data, "HandCounts");
		string table = string.Join(" ", _douDizhuModule.GetTableCards());
		string selected = string.Join(" ", ChooseSelectedCards());

		return
			$"游戏: 斗地主\n" +
			$"Seed: {_matchSeed}\n" +
			$"难度: {_difficulty}\n" +
			$"日志文件: {_logFileName}\n" +
			$"阶段: {FormatPhase(state.Phase)}\n" +
			$"回合: {state.TurnNumber}\n" +
			$"当前行动: {FormatSeat(state.ActiveSeat)}\n" +
			$"地主: {FormatLandlord(landlord)}\n" +
			$"桌面牌组: {(string.IsNullOrWhiteSpace(table) ? "(空)" : table)}\n" +
			$"手牌计数: {FormatHandCounts(handCounts)}\n" +
			$"AI 决策: {_lastAiDecision}\n" +
			$"已选手牌: {(string.IsNullOrWhiteSpace(selected) ? "无" : selected)}\n" +
			$"S0 历史: {FormatHistory(_seatHistories[0])}\n" +
			$"S1 历史: {FormatHistory(_seatHistories[1])}\n" +
			$"S2 历史: {FormatHistory(_seatHistories[2])}";
	}

	private static string FormatSeat(int seat) => $"S{seat}";

	private static string FormatLandlord(int seat) => seat >= 0 ? FormatSeat(seat) : "未确定";

	private static string FormatPhase(string phase) => phase switch
	{
		"Bidding" => "叫分阶段",
		"Playing" => "出牌阶段",
		"Finished" => "已结束",
		_ => string.IsNullOrWhiteSpace(phase) ? "未知" : phase
	};

	private static string FormatResultType(string resultType) => resultType switch
	{
		"LandlordWin" => "地主胜",
		"FarmersWin" => "农民胜",
		_ => string.IsNullOrWhiteSpace(resultType) ? "完成" : resultType
	};

	private static string FormatHandCounts(string handCounts) =>
		string.IsNullOrWhiteSpace(handCounts) || handCounts == "-" ? "-" : handCounts;
}
