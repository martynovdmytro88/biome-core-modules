# CHANGELOG

Flat, by hand, newest on top: `## [x.y.z] — YYYY-MM-DD` with the groups Added · Changed · Fixed · Removed. Entries
are never rewritten; a correction is a new entry. The entries before 0.2.0 follow, in the earlier format, as written.

## [0.2.0] — 2026-11-29

### Added
- `Runtime/` (`Biome.PlayerData`) moved in from the host: `PlayerDataService` (the base service over LocalStore) and
  `PlayerDataStoreEntry` (the record's LocalStore key and version).
- The notifications port: `IPlayerDataNotifications` (`Abstract`, `Changed()`) and its default
  `PlayerDataNotifications` (`Runtime`), which raises the plain C# event `PlayerDataChanged`; `Changed` is `virtual`.
- `Events/` (`Biome.PlayerData.Events`) moved in from the host: `PlayerDataChangedEvent`, the payload a host's bridge
  publishes.
- `Editor/` (`Biome.PlayerData.Editor`) moved in from the host: `PlayerDataEditorMenu`
  (`Biome/PlayerData/ResetToDefaults`).
- `Tests/Editor/Base` (`Biome.PlayerData.Editor.Tests.Base`): `ProductionPlayerDataContractTests`, moved in from the
  host, binds the contract suite to the base service; new cases prove the port is called on a change, the default
  port's event, that the Runtime references no bus, and a derived service.
- The registration manifest: the `biome` section of `package.json`.
### Changed
- `PlayerDataService` is `public` and not `sealed`; `IsFirstLaunch` and `MarkLaunched` are `virtual`, and `Store` ·
  `Notifications` · `HasLaunched` are visible to a derived service. It takes `IPlayerDataNotifications` in place of
  `IEventPublisher` and calls the port where it published `PlayerDataChangedEvent`. Behaviour is otherwise unchanged.
- `README.md` and `CHANGELOG.md` live in `Documentation~/`; the README describes the base, derivation, the port with a
  bridge example and the manifest.
- `description` no longer says the implementation lives in the host; the dependency `com.biome.localstore` is 0.2.0.
### Removed
- The dependency on `com.biome.eventbus`; no asmdef of the package references the bus.
- The `IsFirstLaunch` debug log in the `PlayerDataService` constructor.
- `Templates~/` (the Runtime · Installers · InstallersMock · Tests/Host · Events · Editor skeletons of the host layers).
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
| v0.1 | 2026-11-03 19:00 +0200 | **Initial cut.** Package 0.1.0: Abstract, Data and Fakes cut from the Marauders Unity project as an embedded package; assembly names and namespaces unchanged. |
| v0.2 | 2026-11-03 21:58 +0200 | **Empty archive folder tracked.** Package 0.1.1: CHANGELOG/.gitkeep added so a clean git checkout has the folder its .meta declares; no contract or code change. |
| v0.3 | 2026-11-03 23:39 +0200 | **Host skeleton templates completed.** Package 0.1.2: Templates~ completed for create_module host-only mode: Runtime, Installers, InstallersMock, Tests/Host, Events and Editor skeletons under the real host class names; dependencies on 0.1.2; no contract or code change. |
| v0.4 | 2026-11-06 18:41 +0200 | **Host test templates follow the first host.** Package 0.1.3: the Tests/Host asmdef template references the Data, Events, Fakes and installer layers, LocalStore, EventBus and VContainer the host fixtures need; dependencies on 0.1.3; no contract or code change. |
