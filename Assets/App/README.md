# App

The neutral composition root of a Biome host project, and the working App of this authoring project. It is not a package:
a host receives a copy when it is scaffolded and owns it from then on. There is no `com.biome.app`.

The App is optional — Biome's default implementation of the entry point. Its core (`Biome.App`) names no container type:
`IAppScope` (the scope as the core sees it, with the hooks `OnLoad` · `OnInit` · `OnInitComplete`), the profiles, the
composition root, the host inputs and the states as data. Everything container-bound is **generated** by the `di` slot
variant (`Tools/di-gen`, `di.json` here): the module installers from the packages' manifests, the variant's App scope
and its registration test.

Before the first scene loads, the bootstrap loads `Resources/AppCompositionRoot.asset`, picks a profile and raises its
scope. On the VContainer variant that is VContainer's root scope: one instance in DontDestroyOnLoad, the parent of every
scene `LifetimeScope` with no setup, disposed when it is destroyed (quit / leaving play mode); the `VContainerSettings` it
needs is created in code, so the project carries no settings asset.

- `Core/` — `IAppScope`: `RaiseRoot` · `Resolve` · `Shutdown` and the hooks, in this order: `OnLoad` (the scope holds its
  profile, nothing registered) · `OnInit` (the container is built) · `OnInitComplete` (the flow entered its first state;
  the composition root calls it).
- `Bootstrap/` — `AppCompositionRoot` (SO): `_profileId` (the `AppProfile` file name in `Resources/`), its only serialized
  field; `Active` (the live root, an `IAppScope`). The mechanism names no module type; the configs init is the first act
  of `InitState`.
- `Composition/` — `AppProfile` (the scope prefab's `IAppScope` component) · `AppInputs` (the modules' host inputs over
  a profile's environment and flow: the LocalStore registry and limits, the flow descriptors) · `Profiles/Game.prefab`.
- `States/` — the state catalog as data (`AppStateCatalog.Entry`: a state, its installer and its own scope registrations
  as `StateService` — a face over an impl or over a DI-free factory), the flow starter, `Init` with its scenario handlers,
  and `Emergency`.
- `di.json` — the host composition the generator reads: the variant, the plugged modules, the expressions of the host
  inputs, the port overrides (the bus bridges), the profiles the registration test builds.
- `Generated/` (`Biome.App.Generated`, emitted — do not edit) — `AppModules` (the module installers in topological order
  over `AppInputs`), the VContainer variant's `AppProfileScope` (an `IAppScope`; `Compose` registers a copy of the flow,
  the modules, then the states) · `GameScope` · `AppStatesInstaller`; `Generated/Tests/` (`Biome.App.Generated.Tests`,
  EditMode) — the registration test: each profile's composition built into a container, every declared face of every
  module and every host input resolved.
- `Config/` — `AppFlow.asset` and the configs environments.
- `Modules/` — the host layers of the six core modules, under `modulesFolder` of `Assets/BiomeUtils/biome-utils.json`.
- `Editor/` — `PlayModeStartSceneHook`: editor play mode starts from `Assets/Boot/Boot.unity` (build index 0); a PlayMode
  test run keeps the runner's own scene.
- `Tests/` (`Biome.App.Tests`, PlayMode) — the root over the real start path; `Tests/TestFlow/` is the `Test` profile.

## Copied as is

These work in a host unchanged, once the scaffolder's substitutions are applied:

- `Core/`, `Bootstrap/`, `Composition/AppProfile.cs`, `Composition/Profiles/`, `Resources/`, `Editor/`, `AssemblyInfo.cs`.
- `States/AppStatesInstaller.cs`, `States/ConfigFlowDescriptorProvider.cs`, `States/StateFlowStarter.cs`, `States/Scenario/`,
  `States/Init/InitStateInstaller.cs`, the scenario handlers, `States/Emergency/`.
- `Config/`, `Tests/`, `Assets/Boot/Boot.unity`, `Assets/Builder/`, the repository root's `.editorconfig`.

Build Settings must list `Assets/Boot/Boot.unity` at index 0: the flow starts only from that scene.

## A host writes here

- `States/Init/InitState.cs` — the marked line in `EnterAsync`: request the first project state.
- `States/AppStateCatalog.cs` — one entry in `s_app` per project state, created with `create_game_state`.
- `Config/AppFlow.asset` — the project states and transitions. A state's scene is optional; a blank scene loads none.
- `di.json` — the module list, the host input values and the port overrides; then `python3 Tools/di-gen/di-gen.py`
  regenerates `Generated/` and the module installers (`--check` reports a stale file).
- `Composition/AppInputs.cs` — the types the LocalStore registry holds and its limits.
- `States/Emergency/` — what the failure state shows.

## Not updated from the template

A later change here reaches a host only if someone copies it by hand, and nothing reports the difference. The host's copy
is not synchronised back either. The tag `app/vX.Y.Z` marks the version a copy was taken from.

## What the scaffolder substitutes

The files hold real values so that this project compiles; a placeholder is the value's name, not a token in the code.
The table of what the scaffolder substitutes in a host's copy is the scaffolder's: `biome-projects`
`TOOLS/SCAFFOLDER/scaffolder.md` §6 Unity repo.

## Dependencies

The core: UniTask and the `com.biome.*` packages. The VContainer variant adds `jp.hadashikick.vcontainer` (only
`Generated/` and the module installers reference it); `com.unity.addressables` comes with `com.biome.assets`.

## `Modules/`

Real implementations, copied from the first host. `create_module --host_only` lays skeletons with empty classes, and this App
does not compile over them: it needs `GameStatesInstaller.AddState`, `StateInstallerBase`, the installers' constructors and the
modules' host `Config` layers. A new host needs these layers from somewhere, and the choice between copying them and laying
skeletons is the scaffolder's.
