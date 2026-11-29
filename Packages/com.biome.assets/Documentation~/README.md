# com.biome.assets

## Purpose

Loads assets by key or label and keeps them in memory for as long as a **context** holds them. A context is a lifetime
scope (global · game state · window); an asset leaves memory when no context holds it, and a key held by several
contexts is loaded once. A leaf service: it publishes no notifications, persists nothing and references no other
module. Main thread only.

## Layers

Every namespace equals its asmdef `name` (`rootNamespace` equals `name` too).

- `Biome.Assets.Abstract` (`Abstract/`, refs UniTask only, engine-free) — the contract: `IAssetsService`
  (`GlobalContext` · `CreateContext`) · `IAssetsContext` (`CreateChild` · `LoadAsync` by key and by key list ·
  `PreloadByLabelAsync` · `LoadSceneAsync` · `UnloadSceneAsync` · `Release` · `Unload`) · the value types `AssetKey` and
  `AssetLabel` (plain strings, ordinal) and `SceneHandle` (key plus instance id, opaque, no engine type) · the backend
  seam `IAssetBackend` · `ISceneInstance` · `IAssetHandle` (load-by-key · resolve-label · load-scene, no ref counting).
- `Biome.Assets.Data` (`Data/`, engine-free) — reserved: the asmdef exists with no types.
- `Biome.Assets.Config` (`Config/`, refs Data) — reserved: the asmdef exists with no types.
- `Biome.Assets` (`Runtime/`, refs Abstract · Data · Config · UniTask · Addressables) — the base implementation:
  `AssetsService` and `AssetsContext` (`Contexts/`) · `RefStore` (`RefStore/`, one entry per key with its holding
  contexts and one shared in-flight load) · `AddressablesBackend` (`Backends/`, the only Addressables code) ·
  `AssetsFactory` (`CreateAddressables` · `Create(IAssetBackend)`).
- `Biome.Assets.Fakes` (`Fakes/`, Editor-only, not auto-referenced) — `FakeAssetBackend`, the fake of the seam (seed
  assets and scenes, gate loads, read counters).

The package references no DI container and no event bus. It depends on `com.unity.addressables`.

## The base implementation — take, derive or replace

`AssetsService` and `AssetsContext` are public, non-sealed classes with public constructors. `AssetsService`:
`GlobalContext` · `CreateContext` · `Dispose` are `virtual`; `Store` and `Backend` are `protected`, so a derived
service builds its own contexts over the same store. `AssetsContext`: every `IAssetsContext` member is `virtual` (call
the base to keep the holding rules). `RefStore` and `AddressablesBackend` are `public sealed` building blocks: a project
wraps a backend through `IAssetBackend` rather than deriving. `AssetsFactory.CreateAddressables()` is the default
creation point (the base service over Addressables); `AssetsFactory.Create(backend)` builds the same base over any
backend — the fake, a decorator, a project's own. A project takes the base as is, derives from it and overrides what it
needs, or registers its own implementation of the same interface (a decorator, an adapter).

```csharp
public sealed class CountingAssetsService : AssetsService
{
    public CountingAssetsService(IAssetBackend backend) : base(backend) { }

    public int Created { get; private set; }

    public override IAssetsContext CreateContext()
    {
        Created++;
        return base.CreateContext();
    }
}

var service = new CountingAssetsService(new AddressablesBackend());
```

## Registration manifest

The `biome` section of `package.json` is the machine-readable registration (schema and lint:
`Tools/manifest-lint/` of the repository). In words:

- **Registers:** `IAssetsService`, one instance built by `AssetsFactory.CreateAddressables`, singleton per scope; the
  instance is `IDisposable` and disposing it unloads every context. Overridable (a derived service or an own
  implementation in its place).
- **Host inputs:** none.
- **Collects / contributes:** none.
- **Needs:** none · capabilities none.

## Tests

- `Tests/Runtime` (`Biome.Assets.Tests`, not Editor-only) — the abstract suites `AssetsContractTests` (the service and
  its contexts) and `AssetBackendContractTests` (the seam).
- `Tests/Editor` (`Biome.Assets.Editor.Tests`) — the value-type tests and the seam suite on `FakeAssetBackend`.
- `Tests/Editor/Base` (`Biome.Assets.Editor.Tests.Base`) — the base service over the fake backend:
  `FakeBackendAssetsContractTests` (the service suite), `FakeBackendBehaviorTests` (reference counting across contexts,
  the shared in-flight load and its cancellation) and `CanonicalEntryTypeTests` (a key loads once by the asset's own
  type; each caller's type is a view of it). `Tests/Shared` (`Biome.Assets.Tests.Shared`, not Editor-only) holds
  `CanonicalProbe` / `ICanonicalProbe`, the component the canonical-type tests put on their prefab (Unity adds no
  component from an Editor-only assembly).
- `Tests/Runtime/Base` (`Biome.Assets.Tests.Base`, PlayMode) — both suites on Addressables in Use Asset Database mode:
  `AddressablesAssetsContractTests` (the service from `AssetsFactory`) and `AddressablesBackendContractTests` (the
  backend alone). `Tests/Runtime/Base/Editor` (`Biome.Assets.Tests.Base.Editor`) is their prebuild and cleanup: it puts
  the smoke content of `Tests/Runtime/Base/Content` (found by GUID) in a temporary Addressables group, selects Use
  Asset Database, and removes all of it after the run, creating and deleting the Addressables settings when the
  project has none.

A project proves its own implementation: reference `Biome.Assets.Tests` from its test assembly (not Editor-only, so
PlayMode works), derive from the suites and override `CreateService` / `CreateBackend` plus the key, label and scene
members. Requires `com.unity.test-framework` in the project (deliberately not a package dependency). A package outside
`Packages/` also needs an entry in `testables`.

## Decisions kept in code

- **A (context, key) pair is a set.** Loading a key twice in one context holds one reference; one `Release` drops it.
  `Unload` closes the context, unloads its children first, cancels its pending waiters, then releases its keys.
- **Shared loads.** A load in flight is shared by its waiters; one waiter cancelling does not cancel it — the last one
  leaving does. Loading a held key completes synchronously.
- **One canonical type per key.** Every key is loaded once as `UnityEngine.Object`; the caller's `T` is a view taken
  by a cast — a `GameObject` yields its `T` component (an interface included), otherwise `InvalidCastException`.
- **Closed context.** `CreateChild`, both `LoadAsync` and `PreloadByLabelAsync` throw `ObjectDisposedException`
  synchronously; `Release`, `Unload` and `Dispose` are no-ops.
- **Scenes belong to a context.** `LoadSceneAsync` opens the scene additively and the context owns it; each call is a
  new instance with its own `SceneHandle` (no sharing, no ref counting). `UnloadSceneAsync` closes one; a handle the
  context does not own is a no-op. `Unload` / `Dispose` unload every scene the context and its children loaded, not
  awaited. A context closed while a scene is loading unloads that scene again and the load throws
  `OperationCanceledException`. Scenes are not in the `RefStore`.
- **Creation.** `AssetsFactory` is the default creation point and is pure (no container, no state); a derived service
  is built with its own constructor. The caller owns the service and disposes it.

## Not in this slice

Named only; nothing here is promised.

- Any type in `Data/` or `Config/` (load budgets, preload manifests).
- Instantiation, pooling and remote catalog updates.
