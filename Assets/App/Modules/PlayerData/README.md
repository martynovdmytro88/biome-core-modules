# PlayerData

The one home of the player's persistent facts: state that grows with development (tutorial, battle mode, player id once
the backend exists). v0 carries a single fact — whether the player has opened the game before. Persistence goes through
`Biome.LocalStore` only; PlayerData never touches PlayerPrefs directly. Main thread only.

## Package and host

The contract, the base implementation and their tests come from the package `com.biome.playerdata` 0.2.0; its
`Documentation~/README.md` describes them: Abstract (`IPlayerDataService`, the notifications port
`IPlayerDataNotifications`) · Data (`PlayerDataRecord`) · Events (`PlayerDataChangedEvent`) · `Runtime/`
(`Biome.PlayerData`: `PlayerDataService`, the public derivable base over `ILocalStoreService` that reports through the
port · `PlayerDataNotifications`, the default port (a C# event) · `PlayerDataStoreEntry`) · Editor
(`PlayerDataEditorMenu`: `Biome/PlayerData/ResetToDefaults`) · Fakes · `Tests/Editor` (the contract suite and, in
`Tests/Editor/Base`, its binding to the base with the store-backed and port cases).

Here (session 08 retires these):

- `Biome.PlayerData.Installers` (`Installers/`, not auto-referenced) — `PlayerDataInstaller`: one service per scope over
  the scope's `ILocalStoreService`, with `EventBusPlayerDataNotifications` registered as the port — the host bridge
  that publishes `PlayerDataChangedEvent` through the scope's `IEventPublisher`, so the app behaves as before.
- `Biome.PlayerData.Installers.Mock` (`InstallersMock/`, Editor-only, not auto-referenced) — `PlayerDataMockInstaller`:
  the fake, optionally already launched.
- `Biome.PlayerData.Tests.Host` (`Tests/Host/`, EditMode) — `PlayerDataInstallerTests`: both installers resolved in a
  container, and the bridge publishing the change on the bus once.

## Initialization

`AppInputs.LocalStoreRegistry` registers `PlayerDataRecord` in the LocalStore registry and the generated `AppModules` adds `PlayerDataInstaller`; the service
reads the record when the container builds it.

## Extension rule

- **One growing record.** New facts widen `PlayerDataRecord`; there is no record per fact group.
- **A widening is a version bump.** The record is registered with LocalStore as `type → { key, version }`; a shape
  change raises the version, and an old record then reads as `VersionMismatch` (LocalStore has no migration).
- **The previous shape stays frozen** as `PlayerDataRecordV<n>`, registered under the **same key** with its old
  version. On `VersionMismatch` the service reads the older shapes and converts to the current one.
- **The migration is owned by PlayerData**, not by LocalStore or a consumer.
- **v0 = version 1, no migration.** There is no older shape; the first widening lays the chain. Until then a
  `Corrupt` or `VersionMismatch` record reads as a first launch.
