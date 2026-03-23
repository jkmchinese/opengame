# Week 1 Day 1 Checklist

## Goal

Set up a stable project skeleton so game rule implementation can start immediately.

## Tasks

1. Confirm folder convention and namespace root (`OpenGame`).
2. Keep all runtime game modules behind `IGameModule`.
3. Use `GameStateMachine` + `LobbyNavigationService` as the only navigation authority.
4. Keep input sources isolated behind `IInputAdapter`.
5. Keep AI entry behind `IAiPolicy`.

## End-of-day Demo

1. Instantiate `GameStateMachine` and move to Lobby.
2. Enter one module (for example DouDizhuModule).
3. Apply one mock action and inspect snapshot.
4. Exit to Lobby and verify module reset.

## Exit Criteria

- No direct module-to-module dependencies.
- No platform-specific input logic inside game modules.
- Rule documents exist for all 3 MVP games.
