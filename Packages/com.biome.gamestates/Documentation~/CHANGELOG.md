# CHANGELOG

Flat, by hand, newest on top: `## [x.y.z] — YYYY-MM-DD` with the groups Added · Changed · Fixed · Removed. Entries
are never rewritten; a correction is a new entry. The entries before 0.2.0 follow, in the earlier format, as written.

## [0.4.1] — 2026-12-11

### Fixed
- `GameStateMachine` was never disposed: the active base state's scope and the persistent Init scope (sub-states,
  scope, assets context) outlived the machine. `GameStateMachine` is now `IDisposable`; `Dispose()` disposes the
  current base scope, then releases the Init scope (even when the first step throws; the first exception propagates),
  runs no state exit callbacks, and is idempotent. `SwitchAsync` after disposal throws `ObjectDisposedException`; a switch
  in flight disposes the scope it opened and never makes it `Current`. `IGameStateMachine` is unchanged.

## [0.4.0] — 2026-12-11

### Added
- `IGameStateMachine.Pending`: the base state the running switch enters, `null` when no switch runs. The base machine
  sets it when the switch starts (before the exit of the current state) and clears it when the state is recorded as
  `Current`, or when the switch ends without it (a refused request, a failed phase, a cancellation); the scenario
  handler, `OnStateError` and the port's `StateFailed` still see it, `StateSwitched` sees `null`. A queued request is
  not pending until its switch starts. `Current` keeps its meaning (entered and loaded; `null` during a switch).
  `GameStateMachine.Pending` is `virtual`; `MockGameStateMachine.Pending` is always `null`.

### Changed
- A host's own implementation of `IGameStateMachine` (a replacement machine, a test stub) must add `Pending`.

## [0.3.0] — 2026-11-29

### Added
- `StateInstallerBase` (`Runtime`, namespace `Biome.GameStates`) moved in from the host installers layer: it has no DI
  types, so a container-free host (the App core) derives its state installers from the package. The state installer
  template (`Templates~/States/StateInstaller.cs.txt`) uses the new namespace.

## [0.2.0] — 2026-11-29

### Added
- `Runtime/` (`Biome.GameStates`) moved in from the host: `GameStateMachine` (queue, phases, error routing, tagged
  logging), the internal `SubStateService` · `StateErrorRouter` · `StateSwitchLogger` · `StateSwitchQueue` ·
  `BaseStateScope`, and the DI-free seams `IStateScopeFactory` / `IStateScope` · `IBaseStateDescriptorProvider` ·
  `IStateLogSink`.
- `GameStatesFactory.CreateMachine`: the default creation point of the machine (over `IAssetsService`; the Unity console
  as the log sink when none is given).
- `Config/` (`Biome.GameStates.Config`: `GameStatesFlowConfig`, `GameStatesFlowConfigSO`) and `Events/`
  (`Biome.GameStates.Events`: `StateSwitchedEvent`, `StateErrorEvent`) moved in from the host.
- The notifications port: `IStateNotifications` (`Abstract`: `StateSwitched`, `StateFailed`) and its default
  `StateNotifications` (`Runtime`), which raises the plain C# events `Switched` and `Failed` with the `Events` payloads;
  both methods are `virtual`.
- The lifecycle hooks: `GameStateBase` (`Abstract`), an abstract class over `IGameState` with the virtual hooks
  `OnInit` · `OnEnter` · `OnStateLoaded` · `OnStateExit` · `OnDestroy` · `OnDispose` · `OnStateError` and an idempotent
  `Dispose`. The machine and the sub-state service run the same order on both levels; `OnStateError` observes a routed
  failure after the scenario handler and never changes its decision. A plain `IGameState` keeps today's behaviour.
- `StatePhase.Loaded` (appended; the existing values keep their numbers): the phase of `OnStateLoaded`.
- `Editor/` (`Biome.GameStates.Editor`): the state generator core `GameStateGenerator` (id rule, render, generate, the
  templates resolved through the Package Manager) and the window `Biome/GameStates/Create State…` (state id, namespace,
  folder; the last namespace and folder remembered in EditorPrefs). The templates moved in from the host-side generator
  as `Templates~/States/State.cs.txt` · `StateInstaller.cs.txt`; the state template derives from `GameStateBase`.
- `Tests/Editor/Base` (`Biome.GameStates.Editor.Tests.Base`): the production contract bindings and the machine,
  sub-state, error-routing and flow-config tests moved in from the host, over a recording port in place of the bus;
  new `GameStateLifecycleHookTests` (hook order on both levels, the Init state, the error route per hook phase, the
  plain path, the default port, the factory, no bus in the Runtime).
- `Tests/Editor/Generator` (`Biome.GameStates.Editor.Tests.Generator`): the generator core tests.
- The registration manifest: the `biome` section of `package.json`.
### Changed
- `GameStateMachine` is `public` and not `sealed`; `SwitchAsync`, `Current` and `ResolveScene` are `virtual`. It takes
  `IStateNotifications` in place of `IEventPublisher`; the machine, the sub-state service and the error router call the
  port where they published the events. Behaviour is otherwise unchanged.
- `README.md` and `CHANGELOG.md` live in `Documentation~/`; the README describes the base, derivation, the hooks, the
  port with a bridge example and the manifest.
- `description` no longer says the implementation lives in the host; the dependency `com.biome.assets` is 0.2.0.
### Removed
- The dependency on `com.biome.eventbus`; no asmdef of the package references the bus.
- The `InternalsVisibleTo` of the host test assembly (`Biome.GameStates.Tests.Host`); the Runtime opens its internals to
  the package's own `Biome.GameStates.Editor.Tests.Base` only.
- `Templates~/` host skeletons (Runtime · Installers · InstallersMock · Tests/Host · Events); `Templates~/` keeps the
  state templates only.
- The empty `CHANGELOG/` archive folder.

---

# CHANGELOG — Decision & Version Log

> Append-only, via the `changelog` command (the sole writer). Active log = the last 5 entries; older
> entries live in `CHANGELOG/` range files (~20 KB each). Level-specific wording: `CONFIGS/changelog-preamble.md`.

current-version: v0.4

## Archive index

| Range | File |
|-------|------|
| _(none yet)_ | |

## History (active — last 5)

| Version | Date | What changed |
|---------|------|--------------|
| v0.1 | 2026-11-03 19:00 +0200 | **Initial cut.** Package 0.1.0: Abstract, Data, Fakes and the state templates cut from the Marauders Unity project as an embedded package; assembly names and namespaces unchanged. |
| v0.2 | 2026-11-03 21:58 +0200 | **Empty archive folder tracked.** Package 0.1.1: CHANGELOG/.gitkeep added so a clean git checkout has the folder its .meta declares; no contract or code change. |
| v0.3 | 2026-11-03 23:39 +0200 | **Host skeleton templates completed.** Package 0.1.2: Templates~ completed for create_module host-only mode: Runtime, Installers, InstallersMock, Tests/Host and Events skeletons under the real host class names; the state templates moved to the host-side generator; dependencies on 0.1.2; no contract or code change. |
| v0.4 | 2026-11-06 18:41 +0200 | **Host test templates follow the first host.** Package 0.1.3: the Tests/Host asmdef template references the Data, Config, Events, Fakes and installer layers, Assets, EventBus and VContainer the host fixtures need; dependencies on 0.1.3; no contract or code change. |
