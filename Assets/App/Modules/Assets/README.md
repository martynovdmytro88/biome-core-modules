# Assets

## Purpose

Loads assets by key or label over Addressables and keeps them in memory for as long as a **context** holds them. A
context is a lifetime scope (global · game state · window); an asset leaves memory when no context holds it, and a key
held by several contexts is loaded once. A leaf service: it publishes no events, persists nothing and references no
other module. Main thread only.

## Package and host

The contract, the base implementation and their tests come from the package `com.biome.assets` 0.2.0; its
`Documentation~/README.md` describes them: Abstract · Data · Config · `Runtime/` (`Biome.Assets`: `AssetsService` and
`AssetsContext`, the public derivable base · `RefStore` · `AddressablesBackend` · `AssetsFactory` with
`CreateAddressables` and `Create(IAssetBackend)`) · Fakes · the tests (the contract suites, `Tests/Editor/Base` on the
fake backend, `Tests/Runtime/Base` on Addressables with its prebuild and smoke content).

Here (session 08 retires these):

- `Biome.Assets.Installers` (`Installers/`, not auto-referenced) — `AssetsInstaller` (VContainer `IInstaller`): one
  `IAssetsService` per scope through `AssetsFactory.CreateAddressables`, disposed with it. The module's only VContainer
  reference in shipping code.
- `Biome.Assets.Installers.Mock` (`InstallersMock/`, Editor-only, not auto-referenced) — `FakeAssets.CreateService(backend)`
  (the package base over a `FakeAssetBackend`, through `AssetsFactory.Create`); `MockAssetsInstaller`: the same contract
  over a caller-kept `FakeAssetBackend` (seed assets and scenes, read counters).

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
- **Creation through the factory.** The installers register `IAssetsService` through `AssetsFactory` (the default
  creation point of the package) and own the lifetime; the base service is public and derivable (package 0.2.0).

## Not in this slice

Named only; nothing here is promised.

- Any type in `Data/` or `Config/` (load budgets, preload manifests).
- Instantiation, pooling and remote catalog updates.

The section between the markers is emitted by `discover --mode refresh` (unity-cli) from the module's callables
(`[BiomeCallable]` + `///`); never edit it by hand — `discover --mode check` reports drift.

<!-- biome:generated:start -->
<!-- biome:generated:end -->
