# com.biome.gamestates

## Purpose

The state flow of an application: base states switched one at a time by a queued state machine, sub-states switched by
a service owned by their base state, pluggable transitions, scenario handlers for failures and overridable lifecycle
hooks on the state. The unit of work is one switch: the exit of the current state, the applicable transitions, the
entry of the next, every phase guarded and its failure routed. It never holds a state's own logic or content. Main
thread only.

## Layers

Every namespace equals its asmdef `name` (`rootNamespace` equals `name` too).

- `Biome.GameStates.Abstract` (`Abstract/`, refs `Data` · UniTask, engine-free) — the contract: one set of interfaces for
  base states and sub-states (`IGameState`, `IGameStateMachine`, `ISubStateService`, `IStateTransition`,
  `IStateScenarioHandler`, `IStateInstaller`), `StateFailure`, the notifications port `IStateNotifications` and
  `GameStateBase` (the lifecycle hooks).
- `Biome.GameStates.Data` (`Data/`, no refs, engine-free) — `StateLevel`, `StatePhase`.
- `Biome.GameStates.Config` (`Config/`, refs `Data`) — `GameStatesFlowConfig` (the flow: the first state, the states with
  their optional scene, the allowed transitions; `Validate()`) and `GameStatesFlowConfigSO`, its asset.
- `Biome.GameStates.Events` (`Events/`, refs `Data` only, engine-free) — the notification payloads `StateSwitchedEvent`,
  `StateErrorEvent`.
- `Biome.GameStates` (`Runtime/`, refs `Abstract` · `Data` · `Config` · `Events` · `Biome.Assets.Abstract` · UniTask) —
  the base implementation: `GameStateMachine`, `StateNotifications`, `GameStatesFactory`, and the seams a host
  implements over its container: `IStateScopeFactory` / `IStateScope`, `IBaseStateDescriptorProvider`, `IStateLogSink`.
  The sub-state service, the router, the logger and the queue stay internal.
- `Biome.GameStates.Editor` (`Editor/`, Editor-only, not auto-referenced) — the state generator core
  `GameStateGenerator` and its window `Biome/GameStates/Create State…`.
- `Biome.GameStates.Fakes` (`Fakes/`, Editor-only, not auto-referenced) — `FakeGameState`, `MockGameState`,
  `MockGameStateMachine`, `RecordingStateTransition`.

The package references no DI container and no event bus.

## The base implementation — take, derive or replace

`GameStateMachine` is public and derivable: `SwitchAsync`, `Current`, `Pending` and `ResolveScene` (the scene a base
state loads) are `virtual`; call the base to keep the queue and the phases. It owns one child scope per base state under the
persistent Init scope, never two at once, created through `IStateScopeFactory` (the host's container makes the scopes;
the machine never sees it). `GameStatesFactory.CreateMachine(scopes, descriptors, assets, notifications, logSink,
transitions)` is the default creation point: the states' assets contexts are children of `IAssetsService.GlobalContext`,
the log sink defaults to the Unity console. A project takes the base as is, derives from it and overrides what it needs,
or registers its own implementation of the same interface (a decorator, an adapter).

```csharp
public sealed class TracingStateMachine : GameStateMachine
{
    public TracingStateMachine(IStateScopeFactory scopes, IBaseStateDescriptorProvider descriptors, IAssetsContext root,
        IStateNotifications notifications, IStateLogSink log)
        : base(scopes, descriptors, root, notifications, log, null) { }

    protected override AssetKey? ResolveScene(Type target, bool isInit) =>
        target == typeof(LobbyState) ? new AssetKey("scenes/lobby-lite") : base.ResolveScene(target, isInit);
}
```

### `Current` and `Pending` during a switch

`Current` is the base state that is entered and loaded; it is `null` from the start of the exit of the old state until
the new state's `OnStateLoaded` returns. `Pending` covers that gap: it is the state the running switch enters, set when
the switch starts and cleared when the state is recorded as `Current` or the switch ends without it. A hook of the
entering state (`OnEnter`, `OnStateLoaded`), a transition, the scenario handler and `StateFailed` read
`Current == null`, `Pending == <the entering state>`; `StateSwitched` reads `Current == <the state>`,
`Pending == null`. A request made from a hook with `Forget` is queued and becomes pending only when its own switch
starts, so code that needs "the state the game is in or is entering" reads `Current ?? Pending`.

### Machine disposal

`GameStateMachine` is `IDisposable`; `IGameStateMachine` is not. The owner that creates the machine (the host's container
or composition root) disposes it at the end of the session, never a consumer of the interface. `Dispose()` disposes the
current base state's scope first, then releases the persistent Init scope (its sub-states, scope and assets context); the
Init scope is released even when the first step throws, and the first exception propagates. It is synchronous and runs no
state exit callbacks (`OnStateExit`, `OnDestroy`): a state that must stop cleanly is switched away before the owner
disposes. A second call does nothing. After disposal `SwitchAsync` throws `ObjectDisposedException` through the task;
a switch in flight at that moment disposes the scope it opened and never records it as `Current`.

### The state lifecycle hooks — `GameStateBase`

A state derives from `GameStateBase` and overrides the hooks it needs; each default completes at once. A state that
implements only `IGameState` keeps working and gets `EnterAsync` / `ExitAsync` only. The machine (base level) and the
sub-state service (sub level) run the same order, each step guarded in its phase:

| Hook | Phase | Base state | Sub-state |
|---|---|---|---|
| `OnInit` (once per instance) | Init | after the scope opens and the state resolves | after the state resolves |
| `OnEnter` (`IGameState.EnterAsync`) | Start | after the scene and the installer load and the transitions ran | after the transitions ran |
| `OnStateLoaded` | Loaded | after Start, before the switch is recorded and notified | same |
| `OnStateExit` (`IGameState.ExitAsync`) | Stop | after the current sub-state exits | first |
| `OnDestroy` | Unload | before the installer and the scene unload; not for the Init state | after Stop |
| `Dispose` → `OnDispose` | Dispose | before the scope disposes; not for the Init state | after `OnDestroy` |
| `OnStateError(phase, exception)` | — | a routed failure of this state, after the scenario handler | same |

`OnStateLoaded` is where the transition screen hides and input is enabled. `OnStateError` observes only: the scenario
handler alone decides what happens next; an exception thrown by the observer is logged and dropped, a cancellation
passes through. An entry that fails after the state resolved discards it: `OnDestroy` and `Dispose` still run (failures
logged only). `Dispose` is idempotent, because the container that created the instance may dispose it too.

```csharp
public sealed class MenuState : GameStateBase
{
    protected override UniTask OnEnter(CancellationToken ct) => _menu.ShowAsync(ct);
    protected override UniTask OnStateLoaded(CancellationToken ct) { _input.Enable(); return UniTask.CompletedTask; }
    protected override UniTask OnStateExit(CancellationToken ct) { _input.Disable(); return _menu.HideAsync(ct); }
}
```

## Notifications port

The module never publishes to a bus. It reports through `IStateNotifications` (`Abstract`): `StateSwitched(from, to,
level)` once a switch is recorded, `StateFailed(state, level, phase, exception)` after a failure is routed. The default
`StateNotifications` (`Runtime`) raises plain C# events (`Switched` with `StateSwitchedEvent`, `Failed` with
`StateErrorEvent`), so a host without a bus subscribes to them and needs nothing more. A host with a bus writes the
bridge — a few lines implementing the port — and registers it in place of the default:

```csharp
public sealed class EventBusStateNotifications : IStateNotifications
{
    private readonly IEventPublisher _events;
    public EventBusStateNotifications(IEventPublisher events) => _events = events;
    public void StateSwitched(Type from, Type to, StateLevel level) => _events.Publish(new StateSwitchedEvent(from, to, level));
    public void StateFailed(Type state, StateLevel level, StatePhase phase, Exception exception) =>
        _events.Publish(new StateErrorEvent(state, level, phase, exception));
}
```

## Registration manifest

The `biome` section of `package.json` is the machine-readable registration (schema and lint:
`Tools/manifest-lint/` of the repository). In words:

- **Registers:** `IGameStateMachine` by `GameStatesFactory.CreateMachine`, singleton, overridable;
  `IStateNotifications` → `StateNotifications`, singleton, overridable (the host's bridge goes here).
- **Host inputs:** `IBaseStateDescriptorProvider` (which state is Init, where the scenes are) · `IStateScopeFactory`
  (the scopes over the host's container) · `IStateLogSink` (optional; the Unity console otherwise).
- **Collects:** every `IStateTransition` registration (none is fine). **Contributes:** none.
- **Needs:** `IAssetsService` from `com.biome.assets` · capabilities `collection` (the transitions) and `child-scope`
  (one scope per base state under the Init scope).

## Tests

- `Tests/Editor` (`Biome.GameStates.Editor.Tests`) — the abstract suites `GameStateMachineContractTests` (run here on
  `MockGameStateMachine`) and `SubStateServiceContractTests` (on a test-local double), the abstraction-shape tests and
  the test-local states `TestStateA/B/C`. The mock only records requests, so here the suites cover the current state, the
  pending state at rest and the request order only.
- `Tests/Editor/Base` (`Biome.GameStates.Editor.Tests.Base`) — the same suites bound to the base machine and the
  sub-state service over fake scopes, the fake asset backend and a recording port, plus what only the base shows:
  queueing, scopes, scenes, transitions, failure routing, the flow config and `GameStateLifecycleHookTests` (the hook
  order on both levels, the Init state, the error route per hook phase, the plain `IGameState` path, the default port,
  the factory, no bus in the Runtime).
- `Tests/Editor/Generator` (`Biome.GameStates.Editor.Tests.Generator`) — the generator core: templates found, rendered,
  laid, refusals.
- `Tests/Editor/Consumer` — a consumer needs only `Abstract` and `Fakes`.

A project proves its own implementation: reference `Biome.GameStates.Editor.Tests` and `Biome.GameStates.Fakes` from
its test assembly, derive from the suites and override `CreateMachine` / `CreateService`. The suites switch A, then B,
then C, so a machine that needs an Init state first maps `TestStateA` to it. Requires `com.unity.test-framework` in the
project (deliberately not a package dependency). A package outside `Packages/` also needs an entry in `testables`.

## Component templates

`Templates~/States/` holds the text templates of a state (`State.cs.txt`: a `GameStateBase` with `OnEnter` and
`OnStateLoaded`) and of its installer (`StateInstaller.cs.txt`: a `StateInstallerBase` (`Runtime`) with no dependents), tokens
`{{StateId}}` and `{{Namespace}}`. `Biome.GameStates.Editor.GameStateGenerator` lays them as
`<folder>/<StateId>State.cs` and `<StateId>StateInstaller.cs` and refuses an existing folder; the window
`Biome/GameStates/Create State…` asks for the id, the namespace and the parent folder. A host's own tooling may wrap the
core (the state is never registered in a flow by the generator).

## Decisions kept in code

- `Abstract` references `Data` (and UniTask) because `StateFailure`, `IStateNotifications` and `GameStateBase` carry
  `StateLevel` and `StatePhase`; `Abstract` opens its internals to `Biome.GameStates` only, so the machine drives the
  protected hooks through internal entry points and the public surface stays the hooks themselves.
- `StatePhase.Loaded` is appended: the existing phase values keep their numbers.
- A failure goes log → scenario handler → `OnStateError` (a `GameStateBase` only) → the port; the port is called even
  when the handler or the observer throws. A transition failure has no state instance, so no `OnStateError`.
- The payloads are readonly structs that reference only `Data`; the port, not the payloads, is the module's surface.
