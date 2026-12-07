# CHANGELOG

Flat, by hand, newest on top: `## [x.y.z] — YYYY-MM-DD` with the groups Added · Changed · Fixed · Removed. Entries
are never rewritten; a correction is a new entry. The entries before 0.2.0 follow, in the earlier format, as written.

## [0.4.0] — 2026-12-07

### Added
- Tag-typed buses, additive: `IEventPublisher<TChannel>` · `IEventSubscriber<TChannel>` · `IEventBus<TChannel>`,
  `EventBus<TChannel>`, `EventBusFactory.Create<TChannel>` and the fake `RecordingEventBus<TChannel>`.
### Changed
- `RecordingEventBus` is no longer `sealed`. Behaviour is unchanged.

## [0.3.0] — 2026-11-29

### Changed
- `EventBusFactory.Create`: `config` is optional; `null` takes the defaults of a new `EventBusConfig`, as the manifest
  declares the input optional (the `di` generator passes the host's value or none).

## [0.2.0] — 2026-11-29

### Added
- `Runtime/` (`Biome.EventBus`) moved in from the host: `EventBus` (the base bus), `EventBusFactory` (the default
  creation point), `DebugLogEventErrorSink` (the default sink) and the internal channel machinery.
- `Tests/Editor/Base` (`Biome.EventBus.Editor.Tests.Base`): `ProductionEventBusContractTests`, moved in from the host,
  binds the contract suite to the base bus; a new case proves a derived bus (B10).
- The registration manifest: the `biome` section of `package.json`.
### Changed
- `EventBus` is `public` and not `sealed`; `Publish` · `Subscribe` · `Channel` · `Dispose` are `virtual`. Behaviour
  and the zero-allocation hot path are unchanged.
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
| v0.1 | 2026-11-03 18:56 +0200 | **Initial cut.** Package 0.1.0: Abstract, Data, Config and Fakes cut from the Marauders Unity project as an embedded package; assembly names and namespaces unchanged. |
| v0.2 | 2026-11-03 21:58 +0200 | **Empty archive folder tracked.** Package 0.1.1: CHANGELOG/.gitkeep added so a clean git checkout has the folder its .meta declares; no contract or code change. |
| v0.3 | 2026-11-03 23:39 +0200 | **Host skeleton templates completed.** Package 0.1.2: Templates~ completed for create_module host-only mode: Runtime, Installers, InstallersMock and Tests/Host skeletons under the real host class names; no contract or code change. |
| v0.4 | 2026-11-06 18:41 +0200 | **Host test templates follow the first host.** Package 0.1.3: the Tests/Host asmdef template references the Config and Data layers the host fixture needs; no contract or code change. |
