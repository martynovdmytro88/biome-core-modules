# EventBus

## Purpose

The communication channel between modules: a producer publishes a **readonly, past-tense fact struct**, any number of
independent listeners (UI · controllers · VFX · audio · gameplay) receive it, and the producer knows none of them. The
module never names a payload type — each producer owns its facts. Main thread only.

## Package and host

The contract, the base implementation and their tests come from the package `com.biome.eventbus` 0.2.0; its
`Documentation~/README.md` describes them: Abstract · Data · Config · `Runtime/` (`Biome.EventBus`: `EventBus`, the
public derivable base bus · `EventBusFactory` · `DebugLogEventErrorSink`) · Fakes · `Tests/Editor` (the contract suite,
the consumer fixture and, in `Tests/Editor/Base`, `ProductionEventBusContractTests` on the base bus).

Here (session 08 retires these):

- `Biome.EventBus.Installers` (`Installers/`, not auto-referenced) — VContainer `IInstaller`s: `EventBusInstaller`
  (the base bus through `EventBusFactory.Create`), one bus per scope under `IEventBus` · `IEventPublisher` ·
  `IEventSubscriber`, disposed with the scope. The module's only VContainer reference.
- `Biome.EventBus.Installers.Mock` (`InstallersMock/`, Editor-only, not auto-referenced) — `RecordingEventBusInstaller`
  (the fake).

## Decisions kept in code

- **Delivery.** Synchronous, no queue · `Isolate` by default (the fake is fail-fast) · Publish from a listener is
  depth-first, bounded by the loop guard · a listener added mid-dispatch waits for the next Publish, a disposed one is
  never called again · no ordering guarantee · one bus per DI scope, `Dispose()` drops everything · tracing and the
  thread guard are dev-only · the hot path is a static per-TData slot array indexed by the bus instance — no Type
  lookup, no cast, no allocation after warm-up.
- **Creation through the factory.** `EventBusInstaller` registers `IEventBus` as a Singleton built through
  `EventBusFactory.Create` (the default creation point of the package); the container owns the lifetime and the
  disposal. The base bus is public and derivable (package 0.2.0); a derived bus is built with its own constructor.
- **Namespaces.** Strict: one namespace per asmdef, equal to its `name` (see Layers).
- **Private fields.** `_camelCase` in code and in test fixtures. Renaming the fixture fields is an accepted deviation
  from "tests untouched"; the test bodies and assertions are not changed.

## Not in this slice

Named only; nothing here is promised.

- A seam for `DebugLogEventErrorSink` (public in the package Runtime; injecting `IEventErrorSink` / `IEventTrace` from
  the container is part of it).
- The EventBus change request: a queue / tick delivery.
- `Events/`.
- The rename of the root `IEventBus` to `I<Module>Service`.
- A service that creates a bus or returns an existing one.
- The ECS event pump / job-side queue · the payload-data home · the IL2CPP player run of the suite.

The section between the markers is emitted by `discover --mode refresh` (unity-cli) from the module's callables
(`[BiomeCallable]` + `///`); never edit it by hand — `discover --mode check` reports drift.

<!-- biome:generated:start -->
<!-- biome:generated:end -->
