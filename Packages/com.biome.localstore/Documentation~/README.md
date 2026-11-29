# com.biome.localstore

## Purpose

Small typed key-value persistence for **short-lived, low-volume, non-critical** data (audio/input settings, tutorial
flags, UI preferences). The unit of work is one record per registered type: a versioned envelope under a prefixed key.
**Not a save-game system** — no files, no atomic writes, no migrations. Main thread only; no async, encryption, sync
or per-profile partitioning.

## Layers

Every namespace equals its asmdef `name` (`rootNamespace` equals `name` too).

- `Biome.LocalStore.Abstract` (`Abstract/`, refs none, engine-free) — the contract consumers bind to:
  `ILocalStoreService` (`TryGet / Set / Has / Remove / Clear / Flush`) · `ReadStatus` (`Ok · Missing · Corrupt ·
  VersionMismatch`) · `ILocalStoreRegistry` + `LocalStoreEntry` (`type → { key, version }`, an `IEquatable` value
  type) · `ILocalStoreBackend`, the `string → string` backend seam · the two exceptions. No serializer type in any
  signature.
- `Biome.LocalStore.Data` (`Data/`, engine-free) — the record format facts: envelope `{"v":<int>,"d":<payload>}`,
  manifest = JSON array of own prefixed keys.
- `Biome.LocalStore.Config` (`Config/`) — `LocalStoreKeys` (prefix `ls.`, manifest key `ls.__manifest`) and
  `LocalStoreLimits` (key length · per-value UTF-8 bytes · total budget). The default figures are **placeholders**
  marked for the operator, not verified limits.
- `Biome.LocalStore` (`Runtime/`, refs Abstract · Data · Config, Newtonsoft.Json) — the base implementation:
  `LocalStore` (the base store, `Core/`) · `LocalStoreFactory` (the default creation point) ·
  `PlayerPrefsLocalStoreBackend` (the production backend, the only PlayerPrefs code) · `DictionaryLocalStoreRegistry`
  (a registry built in code). The serializer settings (`LocalStoreJson`, `TypeNameHandling` off) stay internal.
- `Biome.LocalStore.Fakes` (`Fakes/`, Editor-only, not auto-referenced, engine-free) — `InMemoryLocalStoreBackend`, the
  in-memory implementation of the seam.

The package references no DI container and no event bus. It publishes nothing, so it has no notifications port.

## The base implementation — take, derive or replace

`LocalStore` is a public, non-sealed class with a public constructor `(ILocalStoreBackend, ILocalStoreRegistry,
LocalStoreLimits)`; `TryGet` · `Set` · `Has` · `Remove` · `Clear` · `Flush` are `virtual` (call the base to keep the
envelope, the manifest and the limits), and a derived store sees `Backend` · `Registry` · `Limits`. A project
typically overrides `Set` / `Remove` to log or count writes, or `Flush` to batch saves. `PlayerPrefsLocalStoreBackend`
is public with every member `virtual`; `DictionaryLocalStoreRegistry` is derivable (`TryResolve` is `virtual`).

`LocalStoreFactory.CreatePlayerPrefs(registry, limits)` builds the base store over PlayerPrefs;
`LocalStoreFactory.Create(backend, registry, limits)` builds it over any backend (the in-memory fake, a project's own
backend). A project takes the base as is, derives from it and overrides what it needs, or registers its own
implementation of the same interface (a decorator, an adapter).

```csharp
public sealed class LoggingLocalStore : LocalStore
{
    public LoggingLocalStore(ILocalStoreBackend backend, ILocalStoreRegistry registry, LocalStoreLimits limits)
        : base(backend, registry, limits) { }

    public override void Set<T>(T value)
    {
        UnityEngine.Debug.Log(typeof(T).Name);
        base.Set(value);
    }
}
```

## Registration manifest

The `biome` section of `package.json` is the machine-readable registration (schema and lint:
`Tools/manifest-lint/` of the repository). In words:

- **Registers:** `ILocalStoreService`, one instance built by `LocalStoreFactory.CreatePlayerPrefs`, singleton per
  scope; overridable (a derived store, another backend or an own implementation in its place).
- **Host inputs:** `ILocalStoreRegistry` (the host builds the app's registry, e.g. a `DictionaryLocalStoreRegistry`) ·
  `LocalStoreLimits`; both required.
- **Collects / contributes:** none.
- **Needs:** none · capabilities none.

## Tests

- `Tests/Editor` (`Biome.LocalStore.Editor.Tests`) — the abstract suites `LocalStoreBackendContractTests` (the backend
  seam, run here on `InMemoryLocalStoreBackend`) and `LocalStoreContractTests` (the service), the
  `TrackingLocalStoreBackend` helper, and the value-type tests of Abstract and Config.
- `Tests/Editor/Base` (`Biome.LocalStore.Editor.Tests.Base`) — the suites bound to the base:
  `InMemoryLocalStoreContractTests` (the base store over the in-memory backend, plus derivation) ·
  `PlayerPrefsLocalStoreContractTests` (the base store over PlayerPrefs; cleans only the keys it touched, never
  `DeleteAll`) · `PlayerPrefsLocalStoreBackendContractTests` (the seam on PlayerPrefs).

A project proves its own implementation: reference `Biome.LocalStore.Editor.Tests` from its test assembly, derive from
the suites and override `CreateBackend` and `CreateStore`. Requires `com.unity.test-framework` in the project
(deliberately not a package dependency). A package outside `Packages/` also needs an entry in `testables`.

## Decisions kept in code

- **Records.** Manifest of own keys + common prefix (`Clear()` walks the manifest, never the backend's bulk delete; a
  dangling entry is pruned on read) · version per record · one strict read policy (any parse failure → `Corrupt`) ·
  size in UTF-8 bytes, a violation throws with the store unchanged · raw-string cache, never the object.
- **Serializer.** One module-owned `JsonSerializerSettings`, never per-caller; it stays internal.
- **Creation.** An instance behind the contract, no static. `LocalStoreFactory` is the default creation point and is
  pure (no container, no state); a derived store is built with its own constructor.
- **Lifecycle.** `Flush()` is the caller's; no engine lifecycle in the module.
- **Registry.** Type registration exists only on the concrete `DictionaryLocalStoreRegistry`; widening
  `ILocalStoreRegistry` would change the contract.
- **Namespaces.** Strict: one namespace per asmdef, equal to its `name`.

## Not in this slice

Named only; nothing here is promised.

- Concrete limit values · registry authoring · a non-throwing probe · the AOT device build.
