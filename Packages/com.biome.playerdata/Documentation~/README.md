# com.biome.playerdata

## Purpose

The one home of the player's persistent facts: state that grows with development (tutorial, battle mode, player id once
a backend exists). v0 carries a single fact — whether the player has opened the game before. The unit of work is one
growing record persisted through `com.biome.localstore`; PlayerData never touches PlayerPrefs directly. Main thread
only.

## Layers

Every namespace equals its asmdef `name` (`rootNamespace` equals `name` too).

- `Biome.PlayerData.Abstract` (`Abstract/`, refs none, engine-free) — the contract: `IPlayerDataService`
  (`IsFirstLaunch { get; }` · `MarkLaunched()`; `IsFirstLaunch` is a session snapshot, read once at startup and
  unchanged for the whole session) · `IPlayerDataNotifications`, the notifications port (`Changed()`).
- `Biome.PlayerData.Data` (`Data/`, refs none, engine-free) — `PlayerDataRecord`, the one growing record (v0 field: the
  has-launched flag).
- `Biome.PlayerData.Events` (`Events/`, refs `Data` only, engine-free) — the notification payload
  `PlayerDataChangedEvent` (no fields; a reader asks `IPlayerDataService` for the state it needs).
- `Biome.PlayerData` (`Runtime/`, refs Abstract · Data · `Biome.LocalStore.Abstract`) — the base implementation:
  `PlayerDataService` (over `ILocalStoreService`, reports through the port) · `PlayerDataNotifications` (the default
  port, a plain C# event) · `PlayerDataStoreEntry` (the record's LocalStore key and version; the only place the key
  literal lives).
- `Biome.PlayerData.Editor` (`Editor/`, Editor-only) — `PlayerDataEditorMenu`: `Biome/PlayerData/ResetToDefaults`
  removes the record from the PlayerPrefs store; a running Play-mode session keeps its snapshot.
- `Biome.PlayerData.Fakes` (`Fakes/`, Editor-only, not auto-referenced, engine-free) — `InMemoryPlayerDataService`, no
  store, same snapshot semantics as the base; records whether `MarkLaunched` was called.

The package references no DI container and no event bus.

## The base implementation — take, derive or replace

`PlayerDataService` is a public, non-sealed class with a public constructor `(ILocalStoreService,
IPlayerDataNotifications)`. It reads the record once at construction (a missing, corrupt or version-mismatched record
reads as a first launch); `MarkLaunched` writes and flushes once and then calls `IPlayerDataNotifications.Changed`.
`IsFirstLaunch` and `MarkLaunched` are `virtual`; a derived service sees `Store` · `Notifications` · `HasLaunched` (the
record's current state, not the session snapshot). A project typically overrides `MarkLaunched` to log or count, or to
write more facts beside the base write. There is no factory: the service is built by its constructor. A project takes
the base as is, derives from it and overrides what it needs, or registers its own implementation of the same interface
(a decorator, an adapter).

```csharp
public sealed class LoggingPlayerDataService : PlayerDataService
{
    public LoggingPlayerDataService(ILocalStoreService store, IPlayerDataNotifications notifications)
        : base(store, notifications) { }

    public override void MarkLaunched()
    {
        UnityEngine.Debug.Log($"MarkLaunched, first launch: {IsFirstLaunch}");
        base.MarkLaunched();
    }
}
```

## Notifications port

The module never publishes to a bus. It reports through `IPlayerDataNotifications` (`Abstract`); the default
`PlayerDataNotifications` (`Runtime`) raises the plain C# event `PlayerDataChanged`, so a host without a bus subscribes
to it and needs nothing more. A host with a bus writes the bridge — a few lines implementing the port — and registers it
in place of the default:

```csharp
public sealed class EventBusPlayerDataNotifications : IPlayerDataNotifications
{
    private readonly IEventPublisher _events;

    public EventBusPlayerDataNotifications(IEventPublisher events)
    {
        _events = events;
    }

    public void Changed()
    {
        _events.Publish(new PlayerDataChangedEvent());
    }
}
```

## Registration manifest

The `biome` section of `package.json` is the machine-readable registration (schema and lint:
`Tools/manifest-lint/` of the repository). In words:

- **Registers:** `IPlayerDataService` → `PlayerDataService`, constructed by the container, singleton per scope,
  overridable · `IPlayerDataNotifications` → `PlayerDataNotifications`, singleton, overridable (a host's bridge in its
  place).
- **Host inputs:** none.
- **Collects / contributes:** none. The record's LocalStore registry entry (`PlayerDataStoreEntry`) is added by the host
  to the registry it gives LocalStore.
- **Needs:** `ILocalStoreService` from `com.biome.localstore` · capabilities none.

## Tests

- `Tests/Editor` (`Biome.PlayerData.Editor.Tests`) — the abstract, store-free contract suite `PlayerDataContractTests`
  (the first-launch snapshot), run here on `InMemoryPlayerDataService`, and the record tests.
- `Tests/Editor/Base` (`Biome.PlayerData.Editor.Tests.Base`) — `ProductionPlayerDataContractTests`: the suite bound to
  the base service over the base LocalStore on its in-memory backend, plus what only the base shows: the snapshot read
  on start, the one-shot write, the failed-read policy (through a test-local store double), the port called once per
  change, the default port's event, no bus reference in the Runtime, and a derived service.
- `Tests/Editor/Consumer` (`Biome.PlayerData.Editor.Tests.Consumer`) — a consumer needs only `Abstract` and `Fakes`.

A project proves its own implementation: reference `Biome.PlayerData.Editor.Tests` from its test assembly, derive from
the suite and override `CreateFresh`. Requires `com.unity.test-framework` in the project (deliberately not a package
dependency). A package outside `Packages/` also needs an entry in `testables`.

## Decisions kept in code

- **One growing record.** New facts widen `PlayerDataRecord`; there is no record per fact group.
- **A widening is a version bump.** The record is registered with LocalStore as `type → { key, version }`; a shape
  change raises the version and an old record then reads as `VersionMismatch` (LocalStore has no migration). The
  previous shape stays frozen as `PlayerDataRecordV<n>` under the same key, and the migration is owned by PlayerData.
- **v0 = version 1, no migration.** Until the first widening, a `Corrupt` or `VersionMismatch` record reads as a first
  launch.
- **A change is reported once.** The port is called only when the stored record actually changes; a second
  `MarkLaunched` is a no-op.
