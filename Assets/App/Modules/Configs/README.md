# Configs

## Purpose

The single entry point to the project's configs: an environment names where each config type is read from, loaders
owned by the config's module turn the raw asset into the config, and a consumer reads it through `IConfigsReader` or
the `IConfig<T>` provider. Configs are immutable after load; there is no re-init within a session. Main thread only.

## Package and host

The contract, the base implementation and their tests come from the package `com.biome.configs` 0.2.0; its
`Documentation~/README.md` describes them: Abstract · Data · `Runtime/` (`Biome.Configs`: `ConfigsService`, the public
derivable base service · `ConfigProvider<T>` · `ResourcesConfigSource` · `ConfigsFactory.Create`) · Fakes ·
`Tests/Editor` (the contract suites and, in `Tests/Editor/Base`, the bindings of the base: service, provider, Resources
reader, provider over the service). Every namespace equals its asmdef `name` (`rootNamespace` equals `name` too).

Here (session 08 retires the installer layers):

- `Biome.Configs.Config` (`Config/`) — the host's environment config (`EnvironmentConfig`).
- `Biome.Configs.Installers` (`Installers/`, not auto-referenced) — the VContainer installer (`ConfigsInstaller`).
- `Biome.Configs.Installers.Mock` (`InstallersMock/`, Editor-only, not auto-referenced) — the mock-profile installer
  (`ConfigsInstallerMock`) and `ConfigsTestEnvironment`.
- `Biome.Configs.Tests.Host` (`Tests/Host/`, EditMode) — what needs the environment config or the container: the
  environment (`EnvironmentConfigContractTests`, `EnvironmentConfigTests`: unresolvable names, the duplicate guard) and
  the installer (`ConfigsInstallerTests`, `ConfigsInstallerEnvironmentTests`: a real container, mock parity).

There is no `Events/` layer.

## Installer contract

`ConfigsInstaller` is a plain class: it takes the environment by reference in its constructor (null throws
`ArgumentNullException`). `Install` registers that instance as `IConfigsEnvironment` and hands the service no base
configs. The boot resolves `IConfigsService` and `IConfigsEnvironment` from the container and calls
`InitializeAsync`. No environment is loaded by name here.
