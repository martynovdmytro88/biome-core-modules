# CHANGELOG

Flat, by hand, newest on top: `## [x.y.z] — YYYY-MM-DD` with the groups Added · Changed · Fixed · Removed. Entries
are never rewritten; a correction is a new entry. The entries before 0.2.0 follow, in the earlier format, as written.

## [0.3.1] — 2026-12-14

### Fixed
- `AddressablesConfigSource.ReadAsync` completes outside Play Mode. Addressables completes an operation only from the
  update hook of its scene object, which in Edit Mode runs only on a player-loop update and stops for good once a
  Play Mode entry has destroyed it, so the read hung (EditMode suites timed out). In the Editor outside Play Mode the
  reader now gives the hook one frame, with the token honoured, then completes the operation synchronously; Play
  Mode and builds keep awaiting the handle.
### Added
- `Tests/Editor/Base`: `AddressablesConfigSourceEditModeTests`, the reader in Edit Mode over the PlayMode fixture's
  prebuild step; `Biome.Configs.Editor.Tests.Base` references `Biome.Configs.Addressables` and `Biome.Configs.Tests.Base`.

## [0.3.0] — 2026-12-14

### Added
- `ConfigSourceKind.Addressables` (value 1; `Resources` stays 0).
- `Addressables/` (`Biome.Configs.Addressables`): `AddressablesConfigSource`, the reader by address, and
  `ConfigSourceReaders.Create()`, which builds the dispatcher over both kinds.
- `ConfigSourceReader` in `Runtime/`: the dispatcher that reads each source through the reader of its kind.
- `Tests/Runtime` (`Biome.Configs.Tests`) and `Tests/Runtime/Base`: the Addressables reader contract in PlayMode, with
  an Editor-only prebuild step for its temporary group.
- Dependency `com.unity.addressables` 4.2.0.
### Changed
- The registration manifest builds `IConfigSourceReader` with `ConfigSourceReaders.Create` instead of
  `ResourcesConfigSource`.
- `ConfigSourceReaderContractTests<TAsset>` moved from `Biome.Configs.Editor.Tests` to `Biome.Configs.Tests`: a suite
  derived from it references that assembly and namespace.

## [0.2.0] — 2026-11-29

### Added
- `Runtime/` (`Biome.Configs`) moved in from the host: `ConfigsService` (the base service), `ConfigProvider<T>` (the
  open-generic provider) and `ResourcesConfigSource` (the default source reader).
- `ConfigsFactory.Create(sourceReader, loaders[, baseConfigs])`: the default creation point of the service over a fresh
  `ConfigStore`.
- `Tests/Editor/Base` (`Biome.Configs.Editor.Tests.Base`): `ProductionConfigsServiceContractTests`,
  `ProductionConfigProviderContractTests`, `ResourcesConfigSourceContractTests` and `ConfigProviderServiceTests`, moved
  in from the host, bind the contract suites to the base (over the fake environment and a test-local Resources asset);
  `ConfigsDerivationTests` proves the factory and a derived service and provider.
- The registration manifest: the `biome` section of `package.json`.
### Changed
- `ConfigsService`, `ConfigProvider<T>` and `ResourcesConfigSource` are not `sealed`. `ConfigsService.TryGet` ·
  `InitializeAsync` · `LoadAllAsync`, `ConfigProvider<T>.Value` and `ResourcesConfigSource.ReadAsync` are `virtual`;
  `Store` · `SourceReader` · `Loaders` and `Reader` are visible to a derived class; `ConfigsService.MaxLoadAttempts` is
  `public`. Behaviour is unchanged.
- `README.md` and `CHANGELOG.md` live in `Documentation~/`; the README describes the base, derivation and the manifest.
- `description` no longer says the implementation lives in the host.
### Removed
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
| v0.1 | 2026-11-03 18:59 +0200 | **Initial cut.** Package 0.1.0: Abstract, Data and Fakes cut from the Marauders Unity project as an embedded package; added IConfigsEnvironmentGuard to Abstract. |
| v0.2 | 2026-11-03 21:58 +0200 | **Empty archive folder tracked.** Package 0.1.1: CHANGELOG/.gitkeep added so a clean git checkout has the folder its .meta declares; no contract or code change. |
| v0.3 | 2026-11-03 23:39 +0200 | **Host skeleton templates completed.** Package 0.1.2: Templates~ completed for create_module host-only mode: Runtime, Installers, InstallersMock and Tests/Host skeletons under the real host class names; no contract or code change. |
| v0.4 | 2026-11-06 18:41 +0200 | **Version aligned with the other packages.** Package 0.1.3: no change of its own; the six packages move together to 0.1.3. |
