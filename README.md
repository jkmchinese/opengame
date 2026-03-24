# OpenGame

Language / 语言: [English](README.md) | [简体中文](README.zh-CN.md)

OpenGame is an open-source, local-first Chinese board/card game collection.

Current target is MVP Alpha: playable core loops for three games with testable rule engines.

## 1. MVP Scope

- Platforms: Windows + Android (Godot 4 .NET target)
- Mode: offline single-player
- MVP games: Dou Dizhu, Xiang Qi, Sheng Ji
- Non-goals (current stage): account system, online matchmaking, payment/shop, tournament backend

## 2. Current Implementation Status

### 2.1 Core Framework

- Unified game lifecycle interface: Init, StartMatch, ApplyAction, GetState, JudgeResult, Reset
- Common runtime model: action/snapshot/result/state machine
- Lobby navigation loop: enter game -> play -> exit to lobby

Main files:
- [src/Core/Interfaces/IGameModule.cs](src/Core/Interfaces/IGameModule.cs)
- [src/Core/State/GameStateMachine.cs](src/Core/State/GameStateMachine.cs)
- [src/Lobby/LobbyNavigationService.cs](src/Lobby/LobbyNavigationService.cs)

### 2.2 Dou Dizhu

Implemented:
- 54-card model + shuffle/deal
- Hand classifier (single/pair/triple/sequence/bomb/rocket etc.)
- Play validator and beat logic
- Full match loop (bidding, landlord assignment, play, scoring)
- AI levels: Easy / Normal / Hard

Main files:
- [src/GameModules/DouDizhu/DouDizhuModule.cs](src/GameModules/DouDizhu/DouDizhuModule.cs)
- [src/AI/DouDizhu/DouDizhuEasyAi.cs](src/AI/DouDizhu/DouDizhuEasyAi.cs)
- [src/AI/DouDizhu/DouDizhuNormalAi.cs](src/AI/DouDizhu/DouDizhuNormalAi.cs)
- [src/AI/DouDizhu/DouDizhuHardAi.cs](src/AI/DouDizhu/DouDizhuHardAi.cs)

### 2.3 Xiang Qi

Implemented:
- Full board model and initial setup
- Legal move generation for all piece types
- Check / checkmate / stalemate / flying-general detection
- Module-level action handling: move + surrender

Main files:
- [src/GameModules/XiangQi/XiangQiModule.cs](src/GameModules/XiangQi/XiangQiModule.cs)
- [src/GameModules/XiangQi/MoveGenerator.cs](src/GameModules/XiangQi/MoveGenerator.cs)
- [src/GameModules/XiangQi/CheckDetector.cs](src/GameModules/XiangQi/CheckDetector.cs)

### 2.4 Sheng Ji

Implemented:
- 108-card double-deck model
- Trump context and card-category order
- Play classification (single/pair/tractor/mixed)
- Follow-suit and trick winner validation
- Full round flow: declaration -> kitty exchange -> 25 tricks -> scoring

Main files:
- [src/GameModules/ShengJi/ShengJiModule.cs](src/GameModules/ShengJi/ShengJiModule.cs)
- [src/GameModules/ShengJi/ShengJiPlayClassifier.cs](src/GameModules/ShengJi/ShengJiPlayClassifier.cs)
- [src/GameModules/ShengJi/ShengJiPlayValidator.cs](src/GameModules/ShengJi/ShengJiPlayValidator.cs)

## 3. Test Status and Validation

Current baseline:
- 68/68 tests passing
- Test runner: custom lightweight replay runner (no external framework dependency)

Run tests:

```powershell
cd tests
dotnet run
```

Main test suites:
- [tests/DouDizhuTests.cs](tests/DouDizhuTests.cs)
- [tests/XiangQiTests.cs](tests/XiangQiTests.cs)
- [tests/ShengJiTests.cs](tests/ShengJiTests.cs)
- [tests/Week4RegressionTests.cs](tests/Week4RegressionTests.cs)

Week4 regression includes:
- Difficulty profile gradient checks
- Hard AI completion and bid-quality regression
- Multi-seed matrix runs
- Lobby enter/exit stability loop
- Xiang Qi legal-move stress check

## 4. Godot Integration (Windows Runtime)

The project now includes a runnable Godot 4.5 .NET frontend under [opengame-godot](opengame-godot).

Implemented:
- Godot project setup and C# build pipeline integration
- Lobby scene with game selection and difficulty selection
- Playable Dou Dizhu UI loop (human seat + AI seats)
- Playable Xiang Qi UI loop (board interaction + AI response + surrender)
- Playable Sheng Ji UI loop (declaration / kitty exchange / trick flow)
- Existing tested Dou Dizhu AI reuse from [src/AI/DouDizhu](src/AI/DouDizhu)
- Godot-side reusable AI integration for Xiang Qi and Sheng Ji
- Session propagation from lobby to game scene (difficulty + per-match seed)
- In-scene debug panels and operation history for all three games
- One-click debug summary copy/export for test and issue reporting

Main files:
- [opengame-godot/project.godot](opengame-godot/project.godot)
- [opengame-godot/OpenGame.Godot.csproj](opengame-godot/OpenGame.Godot.csproj)
- [opengame-godot/scripts/LobbyUI.cs](opengame-godot/scripts/LobbyUI.cs)
- [opengame-godot/scripts/DouDizhuUI.cs](opengame-godot/scripts/DouDizhuUI.cs)
- [opengame-godot/scripts/XiangQiUI.cs](opengame-godot/scripts/XiangQiUI.cs)
- [opengame-godot/scripts/ShengJiUI.cs](opengame-godot/scripts/ShengJiUI.cs)
- [opengame-godot/scripts/BootstrapManager.cs](opengame-godot/scripts/BootstrapManager.cs)

Build Godot C# solution:

```powershell
cd opengame-godot
..\tools\godot\Godot_v4.5.2-stable_mono_win64_console.exe --headless --path . --build-solutions --quit
```

## 5. Match Logging and Debugging (Godot Output + Console + File)

All three Godot game UIs now log key match progression through a unified logger:
- Godot Output window (`GD.Print`)
- Console (`Console.WriteLine`)
- File log per match

Logger implementation:
- [opengame-godot/scripts/MatchLogger.cs](opengame-godot/scripts/MatchLogger.cs)

Captured events include:
- session start/end (game/difficulty/seed)
- user actions (bid/play/pass + accepted/rejected)
- AI decisions (seat/phase/table hand type/final action)
- match result summary
- trick/turn progression and operation history for Xiang Qi / Sheng Ji

File logs are written to:
- `user://logs`
- On Windows this typically resolves to `%APPDATA%/Godot/app_userdata/opengame/logs`

In-game status/debug panels now show:
- active difficulty and seed
- current log file name
- latest AI decision line
- operation history / current hands / current trick state (depending on the game)

Each game scene also includes two test-oriented debug actions:
- `Copy Debug Summary`: copy current game snapshot to the clipboard
- `Save Debug Summary`: export current game snapshot to `user://logs/debug-summaries`

Typical summary contents include:
- current phase / turn / active seat
- visible hand counts and table/trick state
- current AI decision line
- recent operation history

## 6. How to Record Progress (Recommended)

For smooth future development, keep records in two layers:

1. README as the source of truth for high-level status
- Update only milestone-level facts:
	- implemented modules
	- current test count (for example 68/68)
	- latest stable command and baseline

2. Per-change commit discipline for traceability
- One focused commit per feature/fix
- Commit message format:
	- feat: game/module capability
	- test: coverage expansion
	- fix: behavior or regression fix

Practical update checklist before each commit:
- run full suite in [tests](tests)
- ensure [README.md](README.md) status numbers are still correct
- include only related files in commit

## 7. Suggested Ongoing Verification Routine

Before opening a PR or tagging a version:

1. Run full tests: dotnet run in [tests](tests)
2. Smoke run lobby cycle logic in [src/Lobby/LobbyBootstrap.cs](src/Lobby/LobbyBootstrap.cs)
3. Validate three-game minimum complete flow:
- Dou Dizhu full AI match to finish
- Xiang Qi legal move loop + surrender fallback
- Sheng Ji complete 25-trick round
4. Record the latest pass count and date in this README

## 8. Repository Structure

- [references](references): external rule links and source notes
- [docs](docs): architecture and rule specs
- [src](src): core runtime, game modules, AI
- [opengame-godot](opengame-godot): Godot runtime frontend (scenes/scripts)
- [tests](tests): standalone test harness and suites

## 9. Legal Boundary

This project references publicly available rule information only.

It does not reuse any proprietary visual assets, logos, music, or source code from commercial products.
