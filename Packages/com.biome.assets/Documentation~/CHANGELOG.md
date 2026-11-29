# CHANGELOG

Flat, by hand, newest on top: `## [x.y.z] — YYYY-MM-DD` with the groups Added · Changed · Fixed · Removed. Entries
are never rewritten; a correction is a new entry. The entries before 0.2.0 follow, in the earlier format, as written.

## [0.2.0] — 2026-11-29

### Added
- `Runtime/` (`Biome.Assets`) moved in from the host: `AssetsService` and `AssetsContext` (the base service and
  contexts), `RefStore` (the shared reference store), `AddressablesBackend` (the production backend) and
  `AssetsFactory` (`CreateAddressables`, the default creation point).
- `AssetsFactory.Create(IAssetBackend)`: the base service over any backend (the fake, a decorator, a project's own).
- `Config/` (`Biome.Assets.Config`, reserved, no types) moved in from the host.
- `Tests/Editor/Base` (`Biome.Assets.Editor.Tests.Base`): `FakeBackendAssetsContractTests`, `FakeBackendBehaviorTests`
  and `CanonicalEntryTypeTests`, moved in from the host, on the base service over `FakeAssetBackend`; `Tests/Shared`
  (`Biome.Assets.Tests.Shared`): the component probes they put on their prefab.
- `Tests/Runtime/Base` (`Biome.Assets.Tests.Base`, PlayMode): both suites on Addressables, moved in from the host, with
  the prebuild step (`Tests/Runtime/Base/Editor`, `Biome.Assets.Tests.Base.Editor`) and the smoke content
  (`Tests/Runtime/Base/Content`).
- The dependency `com.unity.addressables` 2.11.2.
- The registration manifest: the `biome` section of `package.json`.
### Changed
- `AssetsService` and `AssetsContext` are `public` and not `sealed`, with public constructors; the members a project
  overrides are `virtual`. `RefStore` and `AddressablesBackend` are `public sealed`. Behaviour is unchanged.
- `README.md` and `CHANGELOG.md` live in `Documentation~/`; the README describes the base, derivation and the manifest.
- `description` no longer says the implementation lives in the host.
### Removed
- `InternalsVisibleTo` to host assemblies (`Biome.Assets.Installers.Mock`, `Biome.Assets.Tests.PlayMode`).
- `Templates~/` (the Runtime · Installers · InstallersMock · Tests skeletons of the host layers).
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
| v0.1 | 2026-11-03 18:57 +0200 | **Initial cut.** Package 0.1.0: Abstract, Data and the backend fake cut from the Marauders Unity project as an embedded package; the backend seam is now public in Abstract. |
| v0.2 | 2026-11-03 21:58 +0200 | **Empty archive folder tracked.** Package 0.1.1: CHANGELOG/.gitkeep added so a clean git checkout has the folder its .meta declares; no contract or code change. |
| v0.3 | 2026-11-03 23:39 +0200 | **Host skeleton templates completed.** Package 0.1.2: Templates~ completed for create_module host-only mode: Runtime, Installers, InstallersMock and Tests/Host skeletons under the real host class names; no contract or code change. |
| v0.4 | 2026-11-06 18:41 +0200 | **Addressables test templates.** Package 0.1.3: Templates~/Tests gains PlayMode (both suites over the smoke keys, red until bound), Editor (the temporary-group prebuild and cleanup) and Content (smoke assets with fixed GUIDs), so create_module lays the Addressables fixture; README names it; no contract or code change. |
