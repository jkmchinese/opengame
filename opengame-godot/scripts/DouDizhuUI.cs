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
	private Control? _tableCardsArea;
	private Label? _titleLabel;
	private Label? _seat0HistoryLabel;
	private Label? _seat1HistoryLabel;
	private Label? _seat2HistoryLabel;
	private Label? _seat0HandLabel;
	private Label? _seat1HandLabel;
	private Label? _seat2HandLabel;
	private Label? _selectHintLabel;
	private Button? _bid0Button;
	private Button? _bid1Button;
	private Button? _bid2Button;
	private Button? _bid3Button;
	private Button? _playButton;
	private Button? _passButton;
	private Button? _copyDebugButton;
	private Button? _saveDebugButton;
	private Button? _backButton;
	private Control? _handGrid;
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
		_debugLabel = GetNodeOrNull<Label>("VBoxContainer/DebugPanel/DebugVBox/DebugLabel");
		_tableLabel = GetNode<Label>("VBoxContainer/TableLabel");
		_tableCardsArea = GetNodeOrNull<Control>("VBoxContainer/TableCardsArea");
		_seat0HistoryLabel = GetNode<Label>("VBoxContainer/Seat0HistoryLabel");
		_seat1HistoryLabel = GetNode<Label>("VBoxContainer/Seat1HistoryLabel");
		_seat2HistoryLabel = GetNode<Label>("VBoxContainer/Seat2HistoryLabel");
		_seat0HandLabel = GetNode<Label>("VBoxContainer/Seat0HandLabel");
		_seat1HandLabel = GetNode<Label>("VBoxContainer/Seat1HandLabel");
		_seat2HandLabel = GetNode<Label>("VBoxContainer/Seat2HandLabel");
		_selectHintLabel = GetNodeOrNull<Label>("VBoxContainer/SelectHintLabel");
		_handGrid = GetNode<Control>("VBoxContainer/HandGrid");
		_bid0Button = GetNodeOrNull<Button>("VBoxContainer/BidButtonContainer/Bid0Button");
		_bid1Button = GetNodeOrNull<Button>("VBoxContainer/BidButtonContainer/Bid1Button");
		_bid2Button = GetNodeOrNull<Button>("VBoxContainer/BidButtonContainer/Bid2Button");
		_bid3Button = GetNodeOrNull<Button>("VBoxContainer/BidButtonContainer/Bid3Button");
		_playButton = GetNode<Button>("VBoxContainer/ButtonContainer/PlayButton");
		_passButton = GetNode<Button>("VBoxContainer/ButtonContainer/PassButton");
		_copyDebugButton = GetNodeOrNull<Button>("VBoxContainer/DebugPanel/DebugVBox/DebugButtonContainer/CopyDebugButton");
		_saveDebugButton = GetNodeOrNull<Button>("VBoxContainer/DebugPanel/DebugVBox/DebugButtonContainer/SaveDebugButton");
		_backButton = GetNodeOrNull<Button>("VBoxContainer/BackButton");
		ConfigureDebugPanel(
			GetNodeOrNull<Button>("VBoxContainer/DebugToggleButton"),
			GetNodeOrNull<Control>("VBoxContainer/DebugPanel"));

		if (_bid0Button is not null) _bid0Button.Pressed += () => OnBidPressed(0);
		if (_bid1Button is not null) _bid1Button.Pressed += () => OnBidPressed(1);
		if (_bid2Button is not null) _bid2Button.Pressed += () => OnBidPressed(2);
		if (_bid3Button is not null) _bid3Button.Pressed += () => OnBidPressed(3);
		_playButton.Pressed += OnPlayPressed;
		_passButton.Pressed += OnPassPressed;
		if (_copyDebugButton is not null) _copyDebugButton.Pressed += OnCopyDebugPressed;
		if (_saveDebugButton is not null) _saveDebugButton.Pressed += OnSaveDebugPressed;
		if (_backButton is not null)
		{
			_backButton.Pressed += Exit;
		}
		ApplyCommonGameLayoutStyle(
			_titleLabel,
			_statusLabel,
			GetNodeOrNull<HBoxContainer>("VBoxContainer/ButtonContainer"),
			_backButton);
		if (_bid0Button is not null) ApplyPrimaryButtonStyle(_bid0Button);
		if (_bid1Button is not null) ApplyPrimaryButtonStyle(_bid1Button);
		if (_bid2Button is not null) ApplyPrimaryButtonStyle(_bid2Button);
		if (_bid3Button is not null) ApplyPrimaryButtonStyle(_bid3Button);
		if (_tableLabel is not null)
		{
			_tableLabel.AddThemeColorOverride("font_color", new Color("#e7d3ae"));
			_tableLabel.AddThemeFontSizeOverride("font_size", 15);
		}
		if (_selectHintLabel is not null)
		{
			_selectHintLabel.AddThemeColorOverride("font_color", new Color("#d8c299"));
			_selectHintLabel.AddThemeFontSizeOverride("font_size", 14);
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

	private void OnBidPressed(int score)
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
				["Score"] = score
			}
		});

		RecordHistory(HumanSeat, accepted ? $"叫分 {score}" : $"叫分 {score} 被拒绝");
		MatchLogger.Log($"USER seat={HumanSeat} action=CallScore({score}) accepted={accepted}");
		RunAutoTurns();
		UpdateDisplay($"叫分 {score} {(accepted ? "成功" : "失败")}");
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

		// Snapshot positions of played cards for tween animation
		var ghostPositions = new List<Vector2>();
		if (accepted && _handGrid is not null)
		{
			var children = _handGrid.GetChildren().OfType<Control>().ToArray();
			foreach (int idx in _selectedCardIndexes.OrderBy(i => i))
				if (idx >= 0 && idx < children.Length)
					ghostPositions.Add(children[idx].GlobalPosition);
		}
		var tweenTarget = (_tableCardsArea?.GlobalPosition ?? Vector2.Zero) + new Vector2(22f, 8f);

		_selectedCardIndexes.Clear();
		RunAutoTurns();
		UpdateDisplay($"出牌 {string.Join(" ", cards)} {(accepted ? "成功" : "失败")}");

		if (accepted && ghostPositions.Count > 0)
			LaunchPlayAnimation(ghostPositions, tweenTarget);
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
		var tableCards = _douDizhuModule.GetTableCards().ToList();
		string table = string.Join(" ", tableCards);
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
			_tableLabel.Text = $"桌面牌组: {(tableCards.Count == 0 ? "(空)" : $"{tableCards.Count} 张")}";
		}
		RebuildTableCardsArea(tableCards);

		if (_selectHintLabel is not null)
		{
			if (state.Phase == "Bidding")
			{
				_selectHintLabel.Text = "叫分阶段：请选择 不叫/1/2/3";
			}
			else if (state.Phase == "Playing")
			{
				_selectHintLabel.Text = $"出牌阶段：已选 {_selectedCardIndexes.Count} 张，未选时点击“出牌”会自动建议";
			}
			else
			{
				_selectHintLabel.Text = "对局结束，可返回大厅开始新局";
			}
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

		bool biddingTurn = state.Phase == "Bidding" && yourTurn;
		if (_bid0Button is not null) _bid0Button.Disabled = !biddingTurn;
		if (_bid1Button is not null) _bid1Button.Disabled = !biddingTurn;
		if (_bid2Button is not null) _bid2Button.Disabled = !biddingTurn;
		if (_bid3Button is not null) _bid3Button.Disabled = !biddingTurn;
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
		const float baseX = 12f;
		const float baseY = 14f;
		const float spacing = 34f;
		const float selectedLift = 14f;
		const float cardWidth = 72f;
		const float cardHeight = 98f;
		const float curve = 1.8f;
		float centerIndex = (hand.Count - 1) / 2f;

		for (int index = 0; index < hand.Count; index++)
		{
			int capturedIndex = index;
			bool isSelected = _selectedCardIndexes.Contains(index);
			float relative = index - centerIndex;
			float x = baseX + (index * spacing);
			float y = baseY + (Mathf.Abs(relative) * Mathf.Abs(relative) * curve) - (isSelected ? selectedLift : 0f);
			var button = new Button
			{
				Text = isSelected
					? $"▲ {hand[index]}"
					: hand[index].ToString(),
				Disabled = !enabled,
				CustomMinimumSize = new Vector2(cardWidth, cardHeight),
				ToggleMode = true,
				ButtonPressed = isSelected
			};
			button.Position = new Vector2(x, y);
			button.Size = new Vector2(cardWidth, cardHeight);
			button.PivotOffset = new Vector2(cardWidth * 0.5f, cardHeight * 0.95f);
			button.Rotation = Mathf.DegToRad(relative * 1.8f);
			button.ZIndex = isSelected ? 200 + index : index;
			if (isSelected)
			{
				button.AddThemeColorOverride("font_color", new Color("#fff5da"));
				button.AddThemeStyleboxOverride("normal", BuildCardStyle("#7b5534", "#e4c38f"));
				button.AddThemeStyleboxOverride("pressed", BuildCardStyle("#66462b", "#d5b27f"));
			}
			else
			{
				button.AddThemeColorOverride("font_color", new Color("#3f2b1a"));
				button.AddThemeStyleboxOverride("normal", BuildCardStyle("#f5eddc", "#be9b68"));
				button.AddThemeStyleboxOverride("pressed", BuildCardStyle("#eadfca", "#ad8a59"));
			}

			button.Pressed += () => ToggleCardSelection(capturedIndex);
			_handGrid.AddChild(button);
		}

		float totalWidth = baseX * 2 + cardWidth + ((hand.Count - 1) * spacing);
		_handGrid.CustomMinimumSize = new Vector2(Mathf.Max(420f, totalWidth), 150f);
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

	/// <summary>Tween ghost card panels from hand positions to the table area.</summary>
	private void LaunchPlayAnimation(List<Vector2> fromPositions, Vector2 toPosition)
	{
		for (int i = 0; i < fromPositions.Count; i++)
		{
			var ghost = new Panel();
			ghost.Size = new Vector2(58f, 76f);
			ghost.GlobalPosition = fromPositions[i];
			ghost.ZIndex = 500 + i;
			ghost.MouseFilter = Control.MouseFilterEnum.Ignore;
			AddChild(ghost);
			ghost.AddThemeStyleboxOverride("panel", BuildTableCardStyle("#e8d8b8", "#c09a65"));

			var dest = toPosition + new Vector2(i * 10f, 0f);
			var tween = CreateTween();
			tween.TweenProperty(ghost, "global_position", dest, 0.22f)
				 .SetTrans(Tween.TransitionType.Cubic)
				 .SetEase(Tween.EaseType.Out);
			var capturedGhost = ghost;
			tween.TweenCallback(Callable.From(() => capturedGhost.QueueFree()));
		}
	}

	private void RebuildTableCardsArea(List<Card> tableCards)
	{
		if (_tableCardsArea is null) return;

		foreach (Node child in _tableCardsArea.GetChildren())
		{
			child.QueueFree();
		}

		if (tableCards.Count == 0)
		{
			var emptyLabel = new Label
			{
				Text = "当前无人出牌",
				Position = new Vector2(8, 24)
			};
			emptyLabel.AddThemeColorOverride("font_color", new Color("#c8b18b"));
			_tableCardsArea.AddChild(emptyLabel);
			return;
		}

		const float baseX = 10f;
		const float y = 6f;
		const float cardWidth = 58f;
		const float cardHeight = 76f;
		const float spacing = 42f;

		for (int i = 0; i < tableCards.Count; i++)
		{
			var cardButton = new Button
			{
				Text = tableCards[i].ToString(),
				Disabled = true,
				CustomMinimumSize = new Vector2(cardWidth, cardHeight),
				Position = new Vector2(baseX + i * spacing, y),
				Size = new Vector2(cardWidth, cardHeight),
				ZIndex = i
			};
			cardButton.AddThemeColorOverride("font_color", new Color("#2d1f13"));
			cardButton.AddThemeColorOverride("font_disabled_color", new Color("#2d1f13"));
			cardButton.AddThemeStyleboxOverride("disabled", BuildTableCardStyle("#f4ead7", "#b89563"));
			_tableCardsArea.AddChild(cardButton);
		}

		float totalWidth = baseX * 2 + cardWidth + ((tableCards.Count - 1) * spacing);
		_tableCardsArea.CustomMinimumSize = new Vector2(Mathf.Max(280f, totalWidth), 88f);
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

	private static StyleBoxFlat BuildCardStyle(string fillColorHex, string borderColorHex)
	{
		return new StyleBoxFlat
		{
			BgColor = new Color(fillColorHex),
			BorderColor = new Color(borderColorHex),
			BorderWidthBottom = 2,
			BorderWidthTop = 2,
			BorderWidthLeft = 2,
			BorderWidthRight = 2,
			CornerRadiusTopLeft = 6,
			CornerRadiusTopRight = 6,
			CornerRadiusBottomLeft = 6,
			CornerRadiusBottomRight = 6,
			ContentMarginLeft = 6,
			ContentMarginRight = 6,
			ContentMarginTop = 5,
			ContentMarginBottom = 5
		};
	}

	private static StyleBoxFlat BuildTableCardStyle(string fillColorHex, string borderColorHex)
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
			ContentMarginTop = 4,
			ContentMarginBottom = 4
		};
	}
}
