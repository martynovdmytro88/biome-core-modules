# LocalStore

Small typed key-value persistence over PlayerPrefs for **short-lived, low-volume, non-critical** data (audio/input
settings, tutorial flags, UI preferences). **Not a save-game system** — no files, no atomic writes, no migrations.
Main thread only; no async, encryption, sync or per-profile partitioning.

## Package and host

The contract, the base implementation and their tests come from the package `com.biome.localstore` 0.2.0; its
`Documentation~/README.md` describes them: Abstract · Data · Config · `Runtime/` (`Biome.LocalStore`: `LocalStore`, the
public derivable base store · `LocalStoreFactory` (`CreatePlayerPrefs`, `Create` over any backend) ·
`PlayerPrefsLocalStoreBackend` · `DictionaryLocalStoreRegistry`) · Fakes · `Tests/Editor` (the contract suites and, in
`Tests/Editor/Base`, the in-memory and PlayerPrefs bindings of the base).

Here (session 08 retires these):

- `Biome.LocalStore.Installers` (`Installers/`, not auto-referenced) — `LocalStoreInstaller` (VContainer
  `IInstaller`): one `ILocalStoreService` per scope through `LocalStoreFactory.CreatePlayerPrefs`. The module's only
  VContainer reference in shipping code.
- `Biome.LocalStore.Installers.Mock` (`InstallersMock/`, Editor-only, not auto-referenced) — `InMemoryLocalStore.Create(registry)`
  (namespace `Biome.LocalStore.Fakes`): the package's base store over the in-memory backend through
  `LocalStoreFactory.Create` (public API only); and `LocalStoreMockInstaller`, the mock-profile twin of the installer.
  Takes only the registry.

## Decisions kept in code

Manifest of own keys + common prefix (Clear() walks the manifest, never `DeleteAll`; a dangling entry is pruned on
read) · version per record · one strict read policy (any parse failure → `Corrupt`) · size in UTF-8 bytes, a violation
throws with the store unchanged · raw-string cache, never the object · an instance behind the contract, no static ·
`Flush()` is the caller's, no engine lifecycle in the module · the base store is public and derivable (package
0.2.0); no `InternalsVisibleTo` to the host — the mock compiles through public API · the fake is the real core over an in-memory seam, not a re-implementation, so a
consumer's tests exercise production logic · the mock installer takes only the registry (the fake's limits are
placeholders).

## Not in this slice

Concrete limit values · registry authoring · a non-throwing probe · the AOT device build.

The section between the markers is emitted by `discover --mode refresh` (unity-cli) from the module's callables
(`[BiomeCallable]` + `///`); never edit it by hand — `discover --mode check` reports drift.

<!-- biome:generated:start -->
<!-- biome:generated:end -->
