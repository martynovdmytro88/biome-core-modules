# com.biome.eventbus

## Purpose

The communication channel between modules: a producer publishes a **readonly, past-tense fact struct**, any number of
independent listeners (UI · controllers · VFX · audio · gameplay) receive it, and the producer knows none of them. The
module never names a payload type — each producer owns its facts. Delivery is synchronous; the bus is main-thread only.

## Layers

Every namespace equals its asmdef `name` (`rootNamespace` equals `name` too).

- `Biome.EventBus.Abstract` (`Abstract/`, refs none, engine-free) — the contract: `IEvent<TData>` (typed channel, the
  hot path) · `IEventPublisher` / `IEventSubscriber` / `IEventBus` · `EventListener<TData>(in TData)` ·
  `IEventErrorSink` · `IEventTrace`.
- `Biome.EventBus.Data` (`Data/`, refs none, engine-free) — `ExceptionPolicy` (`Isolate` · `Rethrow`).
- `Biome.EventBus.Config` (`Config/`) — `EventBusConfig` (policy · max dispatch depth · initial listener capacity ·
  tracing).
- `Biome.EventBus` (`Runtime/`, refs Abstract · Data · Config) — the base implementation: `EventBus` (the base bus) ·
  `EventBusFactory` (the default creation point) · `DebugLogEventErrorSink` (the default sink, Unity console); the
  channel machinery is internal.
- `Biome.EventBus.Fakes` (`Fakes/`, Editor-only, not auto-referenced; refs Abstract) — `RecordingEventBus`, the
  recording fake of `IEventBus`; it never ships in a player.

The package references no DI container. It is the bus itself, so it has no notifications port.

## The base implementation — take, derive or replace

`EventBus` is a public, non-sealed class; `Publish<TData>` · `Subscribe<TData>` · `Channel<TData>` · `Dispose` are
`virtual` (call the base to keep delivery). A project typically overrides `Publish` to log, filter or count facts, or
`Dispose` to release what it adds. The channel machinery stays internal: a publish through an `IEvent<TData>` obtained
from `Channel<TData>()` goes straight to the channel and does not pass through an override of `Publish`.
`EventBusFactory.Create(EventBusConfig, IEventErrorSink = null, IEventTrace = null)` builds the base bus; a null sink
logs listener exceptions to the Unity console. A project takes the base as is, derives from it and overrides what it
needs, or registers its own implementation of the same interface (a decorator, an adapter).

```csharp
public sealed class LoggingEventBus : EventBus
{
    public LoggingEventBus(EventBusConfig config) : base(config) { }

    public override void Publish<TData>(in TData data)
    {
        UnityEngine.Debug.Log(typeof(TData).Name);
        base.Publish(in data);
    }
}
```

## Tag-typed buses

`IEventBus<TChannel>` (with `IEventPublisher<TChannel>` / `IEventSubscriber<TChannel>`) is a second bus a consumer asks
for by type, for a stream of facts that must stay apart from the default bus. `TChannel` is a marker the host defines;
the package knows no channel and no consumer of one. It is unrelated to `Channel<TData>()`, the per-payload channel
inside one bus.

- **Take it.** `EventBusFactory.Create<TChannel>()` for the base bus, `RecordingEventBus<TChannel>` in tests (`Abstract`
  and `Fakes` are enough).
- **The instance isolates, not the tag.** Two calls with the same `TChannel` give two buses that do not hear each other:
  build one per scope and give that instance to both sides.
- **Registration is the consumer's.** The manifest registers only the default bus. Register a tag-typed bus under its
  three generic faces only: it is also an `IEventBus` / `IEventPublisher` / `IEventSubscriber`, so registering all its
  interfaces competes with the default bus.
- **Ownership.** As for the default bus: whoever creates it disposes it (the container, for a registered instance).
- **Derivation.** A class derived from `EventBus` is no tag-typed bus; derive from `EventBus<TChannel>` to give a
  channel own behaviour.

## Registration manifest

The `biome` section of `package.json` is the machine-readable registration (schema and lint:
`Tools/manifest-lint/` of the repository). In words:

- **Registers:** `IEventBus` · `IEventPublisher` · `IEventSubscriber`, one instance built by `EventBusFactory.Create`,
  singleton per scope, disposed with it; overridable (a derived bus or an own implementation in its place).
- **Host inputs:** `EventBusConfig`, optional (the defaults otherwise).
- **Collects / contributes:** none.
- **Needs:** none · capabilities none.

## Tests

- `Tests/Editor` (`Biome.EventBus.Editor.Tests`) — the abstract contract suite `EventBusContractTests` (delivery ·
  fail-fast · re-entrancy · (un)subscribe during dispatch · lifetime), run here on `RecordingEventBus`, and the test
  payloads.
- `Tests/Editor/Base` (`Biome.EventBus.Editor.Tests.Base`) — `ProductionEventBusContractTests`: the same suite bound to
  the base bus, plus what only the base shows (dispose guard · isolation and the sink · tracing · thread guard ·
  minimal factory call · derivation · zero allocation on publish).
- Both folders also bind the suite to the tag-typed buses (the fake in `Tests/Editor`, the base in `Tests/Editor/Base`),
  and `Tests/Editor/Base` proves that buses share no delivery.
- `Tests/Editor/Consumer` (`Biome.EventBus.Editor.Tests.Consumer`) — a consumer needs only `Abstract` and `Fakes`.

A project proves its own implementation: reference `Biome.EventBus.Editor.Tests` from its test assembly, derive from
the suite and override `CreateBus` and `CreateRethrowBus`. Requires `com.unity.test-framework` in the project
(deliberately not a package dependency). A package outside `Packages/` also needs an entry in `testables`.

## Decisions kept in code

- **Delivery.** Synchronous, no queue · `Isolate` by default (the fake is fail-fast) · Publish from a listener is
  depth-first, bounded by the loop guard · a listener added mid-dispatch waits for the next Publish, a disposed one is
  never called again · no ordering guarantee · one bus per scope, `Dispose()` drops everything · tracing and the
  thread guard are dev-only · the hot path is a static per-TData slot array indexed by the bus instance — no Type
  lookup, no cast, no allocation after warm-up.
- **Creation.** `EventBusFactory.Create` is the default creation point and is pure (no container, no state); a derived
  bus is built with its own constructor. The caller owns the bus and disposes it.
- **Namespaces.** Strict: one namespace per asmdef, equal to its `name`.

## Not in this slice

Named only; nothing here is promised.

- A queue / tick delivery.
- The ECS event pump / job-side queue · the IL2CPP player run of the suite.
