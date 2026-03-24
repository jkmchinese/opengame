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
		_backButton = GetNodeOrNull<Button>("VBoxContainer/BackButton");

		_bidButton.Pressed += OnBidPressed;
		_playButton.Pressed += OnPlayPressed;
		_passButton.Pressed += OnPassPressed;
		if (_backButton is not null)
		{
			_backButton.Pressed += Exit;
		}

		if (_titleLabel is not null)
		{
			_titleLabel.Text = $"Dou Dizhu ({_difficulty})";
		}

		RunAutoTurns();
		UpdateDisplay("Game started");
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
			UpdateDisplay("Not your bidding turn");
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

		RecordHistory(HumanSeat, accepted ? "Bid 3" : "Bid 3 rejected");
		MatchLogger.Log($"USER seat={HumanSeat} action=CallScore(3) accepted={accepted}");
		RunAutoTurns();
		UpdateDisplay($"Bid(3) accepted={accepted}");
	}

	private void OnPlayPressed()
	{
		if (_douDizhuModule is null) return;

		var state = _douDizhuModule.GetState();
		if (state.Phase != "Playing" || state.ActiveSeat != HumanSeat)
		{
			UpdateDisplay("Not your playing turn");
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
			RecordHistory(HumanSeat, accepted ? "Pass" : "Pass rejected");
			MatchLogger.Log($"USER seat={HumanSeat} action=Pass accepted={accepted}");
			RunAutoTurns();
			UpdateDisplay($"Play->Pass accepted={accepted}");
			return;
		}

		accepted = _douDizhuModule.ApplyAction(new GameAction
		{
			ActionType = "Play",
			ActorSeat = HumanSeat,
			Payload = new Dictionary<string, object> { ["Cards"] = cards }
		});

		RecordHistory(HumanSeat, accepted ? $"Play {string.Join(" ", cards)}" : "Play rejected");
		MatchLogger.Log($"USER seat={HumanSeat} action=Play cards={string.Join(" ", cards)} accepted={accepted}");
		_selectedCardIndexes.Clear();
		RunAutoTurns();
		UpdateDisplay($"Play {string.Join(" ", cards)} accepted={accepted}");
	}

	private void OnPassPressed()
	{
		if (_douDizhuModule is null) return;

		var state = _douDizhuModule.GetState();
		if (state.Phase != "Playing" || state.ActiveSeat != HumanSeat)
		{
			UpdateDisplay("Not your playing turn");
			return;
		}

		bool accepted = _douDizhuModule.ApplyAction(new GameAction
		{
			ActionType = "Pass",
			ActorSeat = HumanSeat,
			Payload = new Dictionary<string, object>()
		});

		RecordHistory(HumanSeat, accepted ? "Pass" : "Pass rejected");
		MatchLogger.Log($"USER seat={HumanSeat} action=Pass accepted={accepted}");
		RunAutoTurns();
		UpdateDisplay($"Pass accepted={accepted}");
	}

	private void UpdateDisplay(string? actionMessage = null)
	{
		if (_douDizhuModule is null || _statusLabel is null) return;

		var state = _douDizhuModule.GetState();
		string hand = string.Join(" ", _douDizhuModule.GetSeatHand(HumanSeat));
		string table = string.Join(" ", _douDizhuModule.GetTableCards());
		int landlord = TryGetInt(state.Data, "LandlordSeat", -1);
		string handCounts = TryGetCounts(state.Data, "HandCounts");
		string extra = actionMessage is null ? string.Empty : $"\nLastAction: {actionMessage}";

		_statusLabel.Text =
			$"Difficulty: {_difficulty}  Seed: {_matchSeed}\n" +
			$"Log: {_logFileName}\n" +
			$"AI: {_lastAiDecision}\n" +
			$"Phase: {state.Phase}\n" +
			$"Turn: {state.TurnNumber}\n" +
			$"ActiveSeat: {state.ActiveSeat}  Landlord: {landlord}\n" +
			$"HandCounts: {handCounts}{extra}";

		if (state.Phase == "Finished" && !_resultLogged)
		{
			var result = _douDizhuModule.JudgeResult();
			MatchLogger.Log($"RESULT finished={result.IsFinished} winner={result.WinnerSeat} type={result.ResultType}");
			_resultLogged = true;
		}

		if (_tableLabel is not null)
		{
			_tableLabel.Text = $"Table: {(string.IsNullOrWhiteSpace(table) ? "(empty)" : table)}";
		}

		if (_seat0HandLabel is not null)
			_seat0HandLabel.Text = $"Seat0 Hand: {FormatCardsByRow(_douDizhuModule.GetSeatHand(0))}";
		if (_seat1HandLabel is not null)
			_seat1HandLabel.Text = $"Seat1 Hand: {FormatCardsByRow(_douDizhuModule.GetSeatHand(1))}";
		if (_seat2HandLabel is not null)
			_seat2HandLabel.Text = $"Seat2 Hand: {FormatCardsByRow(_douDizhuModule.GetSeatHand(2))}";

		if (_seat0HistoryLabel is not null)
			_seat0HistoryLabel.Text = $"Seat0 History: {FormatHistory(_seatHistories[0])}";
		if (_seat1HistoryLabel is not null)
			_seat1HistoryLabel.Text = $"Seat1 History: {FormatHistory(_seatHistories[1])}";
		if (_seat2HistoryLabel is not null)
			_seat2HistoryLabel.Text = $"Seat2 History: {FormatHistory(_seatHistories[2])}";

		if (_titleLabel is not null)
		{
			_titleLabel.Text = state.Phase == "Finished" ? "Dou Dizhu (Finished)" : "Dou Dizhu";
		}

		bool yourTurn = state.ActiveSeat == HumanSeat;
		if (_bidButton is not null) _bidButton.Disabled = !(state.Phase == "Bidding" && yourTurn);
		if (_playButton is not null) _playButton.Disabled = !(state.Phase == "Playing" && yourTurn);
		if (_passButton is not null) _passButton.Disabled = !(state.Phase == "Playing" && yourTurn);

		RebuildHandGrid(state.Phase == "Playing" && yourTurn, hand);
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

	private void RebuildHandGrid(bool enabled, string handText)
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

		UpdateDisplay("Selection updated");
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
			return $"Bid {score}";
		}

		if (action.ActionType == "Play" && action.Payload.TryGetValue("Cards", out var rawCards) && rawCards is List<Card> cards)
		{
			return $"Play {string.Join(" ", cards)}";
		}

		return action.ActionType;
	}

	private static string FormatHistory(List<string> entries)
	{
		return entries.Count == 0 ? "(none)" : string.Join(" | ", entries);
	}

	private static string FormatCardsByRow(IReadOnlyList<Card> cards)
	{
		if (cards.Count == 0) return "(empty)";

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
}
