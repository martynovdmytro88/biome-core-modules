# CHANGELOG — Decision & Version Log

> Append-only, via the `changelog` command (the sole writer). Active log = the last 5 entries; older
> entries live in `CHANGELOG/` range files (~20 KB each). Level-specific wording: `CONFIGS/changelog-preamble.md`.

current-version: v0.9

## Archive index

| Range | File |
|-------|------|
| v0.1 – v0.4 | `CHANGELOG/v0.1-v0.4.md` |

## History (active — last 5)

| Version | Date | What changed |
|---------|------|--------------|
| v0.5 | 2026-11-06 14:48 +0200 | **Host tests in the App copy of the modules.** Assets/App/Modules synced from marauders-unity: Tests/Host fixtures for EventBus, GameStates (with Runtime/AssemblyInfo.cs) and PlayerData that bind the package suites to production; the Assets PlayMode fixtures on Addressables with a temporary group prebuild and cleanup, its Tests/Editor step and Tests/Content; host module READMEs to the package-plus-host layout; README pin example on v0.1.2. |
| v0.6 | 2026-11-06 18:41 +0200 | **Packages 0.1.3: host test templates; App copy with the C2 rest.** Packages 0.1.3: Tests/Host asmdef templates of EventBus, PlayerData and GameStates reference what the host fixtures need; Assets Templates~/Tests lays the Addressables PlayMode, Editor and Content fixture. Assets/App/Modules synced from marauders-unity: Configs host fixtures (environment, Resources reader, provider, installers) and Assets FakeBackendBehavior and CanonicalEntryType with the Tests/Shared probes. App: DefaultStateScenarioHandler sends a failed Init to Emergency and is the one Init handler (EmergencyScenarioHandler removed); the test flow lists Emergency. BiomeUtils Skeleton_Compiles builds the probe as an editor assembly on engine modules. README pin example on v0.1.3. |
| v0.7 | 2026-11-06 19:42 +0200 | **App README: the scaffolder's substitution table moved to its source.** Assets/App/README.md §What the scaffolder substitutes now points at biome-projects TOOLS/SCAFFOLDER/scaffolder.md §6 Unity repo, which holds the table; §Copied as is follows. Text only, no code change. |
| v0.8 | 2026-11-29 15:39 +0200 | **Packages 0.2.0: base implementations in the packages.** Runtime of all six modules moved from Assets/App/Modules into the packages as derivable bases; GameStates and PlayerData publish through their own notifications port (App bridges to the bus), no package references DI or the bus; package.json biome registration manifests with Tools/manifest-lint and the package README template; Documentation~ README and flat CHANGELOG, service templates retired; GameStateBase lifecycle hooks and the game-state generator in com.biome.gamestates; unity 6000.6.11f1. |
| v0.9 | 2026-11-29 20:53 +0200 | **App core module + the di generator.** The App core (Biome.App) names no container: IAppScope with the hooks OnLoad/OnInit/OnInitComplete, AppProfile over an IAppScope component, AppInputs (host inputs), the state catalog as data (StateService). Tools/di-gen: the di slot variant's generator from the package manifests — topological sort by needs.services, capabilities checked per variant (a refusal names the module), the VContainer module installers, the GameStates child-scope adapter and the App scope (Assets/App/Generated), the generated registration test over the Game and Test profiles; di.json is the host composition. StateInstallerBase moved into com.biome.gamestates 0.3.0; EventBusFactory.Create takes an optional config (com.biome.eventbus 0.3.0). ConfigsTestEnvironment namespace = its asmdef (CD1 twin). |
