# CHANGELOG

Flat, by hand, newest on top: `## [x.y.z] — YYYY-MM-DD` with the groups Added · Changed · Fixed · Removed. Entries
are never rewritten; a correction is a new entry. The entries before 0.2.0 follow, in the earlier format, as written.

## [0.2.0] — 2026-11-29

### Added
- `Runtime/` (`Biome.LocalStore`) moved in from the host: `LocalStore` (the base store, with the single module-owned
  serializer settings), `LocalStoreFactory` (the default creation point), `PlayerPrefsLocalStoreBackend` (the
  production backend) and `DictionaryLocalStoreRegistry` (a registry built in code).
- `LocalStoreFactory.Create(backend, registry, limits)`: the base store over any backend (an in-memory fake, a
  project's own backend).
- `Tests/Editor/Base` (`Biome.LocalStore.Editor.Tests.Base`): `InMemoryLocalStoreContractTests`,
  `PlayerPrefsLocalStoreContractTests` and `PlayerPrefsLocalStoreBackendContractTests`, moved in from the host, bind
  the contract suites to the base; a new case proves a derived store.
- The registration manifest: the `biome` section of `package.json`.
- The dependency `com.unity.nuget.newtonsoft-json` 3.2.2 (the base store serializes with it).
### Changed
- `LocalStore` is `public` and not `sealed`, with a public constructor; `TryGet` · `Set` · `Has` · `Remove` · `Clear`
  · `Flush` are `virtual`, and `Backend` · `Registry` · `Limits` are visible to a derived store.
  `PlayerPrefsLocalStoreBackend` is `public`, not `sealed`, every member `virtual`; `DictionaryLocalStoreRegistry` is
  not `sealed`, `TryResolve` is `virtual`. Behaviour is unchanged.
- `README.md` and `CHANGELOG.md` live in `Documentation~/`; the README describes the base, derivation and the manifest.
- `description` no longer says the implementation lives in the host.
### Removed
- `InternalsVisibleTo` to the host assemblies (`Biome.LocalStore.Installers.Mock`, `Biome.LocalStore.Tests.Host`).
- `Templates~/` (the Runtime · Installers · InstallersMock · Tests/Host skeletons of the host layers).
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
| v0.1 | 2026-11-03 18:56 +0200 | **Initial cut.** Package 0.1.0: Abstract, Data, Config and the backend fake cut from the Marauders Unity project as an embedded package; ILocalStoreBackend is now public in Abstract. |
| v0.2 | 2026-11-03 21:58 +0200 | **Empty archive folder tracked.** Package 0.1.1: CHANGELOG/.gitkeep added so a clean git checkout has the folder its .meta declares; no contract or code change. |
| v0.3 | 2026-11-03 23:39 +0200 | **Host skeleton templates completed.** Package 0.1.2: Templates~ completed for create_module host-only mode: Runtime, Installers, InstallersMock and Tests/Host skeletons under the real host class names; no contract or code change. |
| v0.4 | 2026-11-06 18:41 +0200 | **Version aligned with the other packages.** Package 0.1.3: no change of its own; the six packages move together to 0.1.3. |
