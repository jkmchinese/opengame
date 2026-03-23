# System Overview

## Design Principles

1. Module-first: each game is an independent module.
2. Shared lifecycle: all games implement one common runtime contract.
3. Deterministic rules: rule engine logic is test-first and replayable.
4. Cross-input abstraction: mouse and touch map to the same command layer.
5. Future LAN-ready: local state transitions stay sync-friendly.

## Runtime Layers

- Core: game lifecycle, snapshots, result contracts
- Lobby: game selection and navigation orchestration
- GameModules: specific rule engines and adapters
- AI: difficulty policies per game
- Platform: input abstraction and platform-specific adapters

## Navigation Loop

1. Lobby scene opens
2. User selects game + difficulty
3. Module initializes and starts match
4. Match ends or user exits
5. State resets and control returns to lobby

## MVP Non-goals

- Online match making
- Account system
- Payment and in-app commerce
- Tournament backend
