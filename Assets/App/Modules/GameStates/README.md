# GameStates

## Purpose

The state flow of the application: base states switched by a queued state machine, sub-states switched by a service owned by
their base state, pluggable transitions, scenario handlers for failures, and two bus events (switched, error). It never holds
a state's own logic or content; states live in the app, not here.

## Package and host

The contract, the base implementation and their tests come from the package `com.biome.gamestates` 0.2.0; its
`Documentation~/README.md` describes them: Abstract (the interfaces, `StateFailure`, the notifications port
`IStateNotifications`, `GameStateBase` with the lifecycle hooks) · Data (`StateLevel`, `StatePhase`) · Config
(`GameStatesFlowConfig`, `GameStatesFlowConfigSO`) · Events (`StateSwitchedEvent`, `StateErrorEvent`) · `Runtime/`
(`Biome.GameStates`: `GameStateMachine`, the public derivable base · `StateNotifications`, the default port ·
`GameStatesFactory` · the seams `IStateScopeFactory` / `IStateScope`, `IBaseStateDescriptorProvider`, `IStateLogSink`) ·
Editor (the state generator and its window) · Fakes · `Tests/Editor` (the suites; in `Tests/Editor/Base` their binding
to the base with the machine, sub-state, routing, flow-config and hook tests).

Here (session 08 retires these):

- `Biome.GameStates.Installers` (`Installers/`, not auto-referenced) - `GameStatesInstaller` (the machine from
  `GameStatesFactory.CreateMachine` as `IGameStateMachine`, per-state scopes over VContainer: Init scope under the app
  resolver, one child scope per base state), `EventBusStateNotifications` registered as the port — the host bridge that
  publishes `StateSwitchedEvent` and `StateErrorEvent` through the scope's `IEventPublisher`, so the app behaves as
  before — and `StateInstallerBase` (the per-state load/unload order).
- `Biome.GameStates.Installers.Mock` (`InstallersMock/`, Editor-only) - `GameStatesInstallerMock` registers a caller-supplied fake `IGameStateMachine`.
- `Biome.GameStates.Tests.Host` (`Tests/Host/`, EditMode) - the installer and installer-order tests in a VContainer
  container, and the bridge publishing a switch and a failure on the bus.

App states may stay plain `IGameState`; a state that derives from `GameStateBase` gets the hooks.

## State generator

The generator core and the window `Biome/GameStates/Create State…` live in the package (`Biome.GameStates.Editor`,
templates in `Templates~/States`). The `create_game_state` callable is a thin wrapper under the utilities root
(`Assets/BiomeUtils/GameStates/`, see `Assets/BiomeUtils/README.md`) that reads `biome-utils.json` and lays
`<StateId>State` (a `GameStateBase`) and `<StateId>StateInstaller` into `Assets/App/States/<StateId>/`.

- unity-cli: `unity command create_game_state --state_id <StateId>`.

## Decisions kept in code

- `Abstract` references `Data` (and UniTask) because `StateFailure` carries `StateLevel` and `StatePhase`.
- Events are payloads the bridge publishes through `IEventPublisher`, not `IEvent` implementations; `Events` references only `Data`.
