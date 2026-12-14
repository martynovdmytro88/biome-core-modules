# com.biome.configs

## Purpose

The single entry point to the project's configs: an environment names where each config type is read from, loaders
owned by the config's module turn the raw asset into the config, and a consumer reads it through `IConfigsReader` or
the `IConfig<T>` provider. The unit of work is one config type, landed once: base configs at the init, every loader's
config at the load, then the store is frozen. Configs are immutable after load; there is no re-init within a session.
Main thread only.

## Layers

Every namespace equals its asmdef `name` (`rootNamespace` equals `name` too).

- `Biome.Configs.Abstract` (`Abstract/`, refs UniTask, engine-free) — the contract: `IConfigsService` · `IConfigsReader` ·
  `IConfig<T>` · `IConfigLoader` · `IConfigsEnvironment` · `IConfigsEnvironmentGuard` · `IConfigSourceReader` ·
  `ConfigSource` · `ConfigSourceKind` · `ConfigNotInitializedException` · `ConfigLoadException`. UniTask is a deliberate
  exposure in this contract.
- `Biome.Configs.Data` (`Data/`, refs none, engine-free) — module state (`ConfigStore`).
- `Biome.Configs` (`Runtime/`, refs Abstract · Data · UniTask) — the base implementation: `ConfigsService` (the
  service) · `ConfigProvider<T>` (the open-generic provider) · `ResourcesConfigSource` (the only `Resources` code) ·
  `ConfigSourceReader` (the dispatcher by source kind) · `ConfigsFactory` (the default creation point of the service).
- `Biome.Configs.Addressables` (`Addressables/`, refs Abstract · `Biome.Configs` · UniTask · Addressables) — the only
  Addressables code: the reader by address and `ConfigSourceReaders`, the default creation point of the dispatcher.
- `Biome.Configs.Fakes` (`Fakes/`, Editor-only, not auto-referenced) — fakes of the contract (`FakeConfigsService` ·
  `FakeConfigsEnvironment` · `FakeConfigLoader`).

The environment itself (an asset naming a source per config type) is the host's: the package ships the contract
`IConfigsEnvironment` and the fake only. The package references no DI container and no event bus. It publishes
nothing, so it has no notifications port.

## The base implementation — take, derive or replace

`ConfigsService` is a public, non-sealed class with a public constructor `(ConfigStore, IConfigSourceReader,
IReadOnlyList<IConfigLoader>, IReadOnlyList<object> baseConfigs)`; `TryGet` · `InitializeAsync` · `LoadAllAsync` are
`virtual` (call the base to keep the validation, the retry of `MaxLoadAttempts` and the all-or-nothing load), and a
derived service sees `Store` · `SourceReader` · `Loaders`. A project typically overrides `TryGet` for a fallback or a
trace, or `LoadAllAsync` to time the load. `ConfigProvider<T>` is derivable (`Value` is `virtual`, `Reader` is
visible); `ResourcesConfigSource` and `AddressablesConfigSource` are derivable (`ReadAsync` is `virtual`).

## Source readers

The service and every `IConfigLoader` see one `IConfigSourceReader`; a loader never picks a reader by kind. That one
instance is the dispatcher, so an environment may mix kinds, type by type. A project that replaces the reader of a kind
builds a `ConfigSourceReader` with its own reader under that kind.

- **The dispatcher owns its readers.** Disposing it disposes them; do not share a reader instance with another owner.
- **Lifetimes.** The Addressables reader keeps the handle of every asset it returned, because configs stay resident.
  Disposing it releases them, after which the loaded assets must not be touched. A one-off reader (a boot stage that
  copies each asset into a plain config) is disposed right after the load; a registered one is disposed by its
  container.
- **What a failure looks like.** An unknown address and an unknown `Resources` path both surface as
  `InvalidOperationException`; the Addressables reader never lets an `InvalidKeyException` through.
- **A name clash.** Inside any `Biome.Configs.*` namespace the engine class `Addressables` is hidden by the assembly's
  namespace and needs a `using` alias.

`ConfigsFactory.Create(sourceReader, loaders)` builds the base service over a fresh `ConfigStore` with no base configs;
the overload with `baseConfigs` lands those at the init. A project takes the base as is, derives from it and overrides
what it needs, or registers its own implementation of the same interface (a decorator, an adapter).

```csharp
public sealed class FallbackConfigsService : ConfigsService
{
    private readonly object _fallback;

    public FallbackConfigsService(IConfigSourceReader reader, IReadOnlyList<IConfigLoader> loaders, object fallback)
        : base(new ConfigStore(), reader, loaders, Array.Empty<object>())
    {
        _fallback = fallback;
    }

    public override bool TryGet<T>(out T config)
    {
        if (base.TryGet(out config))
        {
            return true;
        }

        config = _fallback as T;
        return config != null;
    }
}
```

## Registration manifest

The `biome` section of `package.json` is the machine-readable registration (schema and lint:
`Tools/manifest-lint/` of the repository). In words:

- **Registers:** `IConfigSourceReader` → the dispatcher from `ConfigSourceReaders.Create`, singleton, overridable (a
  project's own reader; the installer assembly references `Biome.Configs.Addressables`) ·
  `IConfigsService` + `IConfigsReader`, one instance built by `ConfigsFactory.Create` (over the reader and the collected
  loaders), singleton, overridable · the open generic `IConfig<>` → `ConfigProvider<>`, singleton.
- **Host inputs:** `IConfigsEnvironment` (required); the boot passes it to `InitializeAsync`.
- **Collects:** `IConfigLoader` — every loader the owning modules register, possibly none. **Contributes:** none.
- **Needs:** no services · capabilities `collection` and `open-generic`.

## Tests

- `Tests/Editor` (`Biome.Configs.Editor.Tests`) — the abstract suites `ConfigsServiceContractTests`,
  `ConfigsEnvironmentContractTests` and `ConfigProviderContractTests`, run here on the fakes; the dispatcher tests on
  in-memory readers; the value-type and store tests; the reader suite on a test-local in-memory reader.
- `Tests/Runtime` (`Biome.Configs.Tests`, every platform) — the abstract `ConfigSourceReaderContractTests<TAsset>`, here
  so that EditMode and PlayMode suites can both derive from it.
- `Tests/Runtime/Base` (PlayMode) — the suite bound to `AddressablesConfigSource`. Its Editor-only prebuild step makes a
  temporary asset addressable in a temporary group under Use Asset Database and restores the settings afterwards.
- `Tests/Editor/Base` (`Biome.Configs.Editor.Tests.Base`) — the suites bound to the base:
  `ProductionConfigsServiceContractTests` · `ProductionConfigProviderContractTests` · `ResourcesConfigSourceContractTests`
  (over a `ResourcesFixtureAsset` it puts under `Assets/ConfigsResourcesFixture/Resources` and removes) ·
  `ConfigProviderServiceTests` (the provider over the real service) · `ConfigsDerivationTests` (the factory, a derived
  service and provider).
- `Tests/Editor/Consumer` — a consumer needs only `Abstract` and `Fakes`.

A project proves its own implementation: reference `Biome.Configs.Editor.Tests` (the reader suite:
`Biome.Configs.Tests`) from its test assembly, derive from the
suites and override `CreateService`, `CreateEnvironment`, `CreateProvider` and `CreateReader` (with the reader's sources
and asset check). Requires `com.unity.test-framework` in the project (deliberately not a package dependency). A package
outside `Packages/` also needs an entry in `testables`.

## Decisions kept in code

- **One source per config type.** An environment that can hold a duplicate exposes `IConfigsEnvironmentGuard`; the
  service refuses to init when the guard reports one. Two loaders or base configs for one type are refused too.
- **No re-init, no reload.** A second initialization or a second finished load within a session throws.
- **All or nothing.** A loader is retried up to `MaxLoadAttempts` (3) times, at once; the store is filled and frozen
  only when every loader succeeded, so a failed or cancelled step leaves no partial state.
- **Late read.** `ConfigProvider<T>` reads the reader at the moment `Value` is read, so a provider made before the init
  works after it.
- **Namespaces.** Strict: one namespace per asmdef, equal to its `name`.
