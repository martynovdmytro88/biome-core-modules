# biome-core-modules

The Biome core Unity modules as UPM packages, one repository for all of them. A package holds a whole module with no DI
container and no event bus: the abstractions, contract data, fakes, the **base implementation** (`Runtime/`, open for
derivation), the contract test suites as base classes a project's test derives from, and the registration manifest. A
project takes the base as is, derives from it, or replaces it behind the same interface. The DI installers and the bridge
from a module's notifications port to the project's bus live in the host project.

## Packages

| Package | Depends on |
|---|---|
| `com.biome.eventbus` | |
| `com.biome.localstore` | |
| `com.biome.assets` | UniTask, Addressables |
| `com.biome.configs` | UniTask |
| `com.biome.gamestates` | `com.biome.assets`, UniTask |
| `com.biome.playerdata` | `com.biome.localstore` |

`com.biome.localstore` also depends on `com.unity.nuget.newtonsoft-json`. Each package's own `Documentation~/README.md`
covers its purpose, layers, the base implementation, its notifications port (if any), the manifest in words and what a host
must prove; `Documentation~/CHANGELOG.md` is its flat, hand-written changelog.

## The registration manifest

The `biome` section of each `package.json` says what the module registers and what it needs from its host (inputs,
collections, other modules' services, container capabilities), for the `di` variant's installer generator. The schema and
the lint live in `Tools/manifest-lint/` (`python3 Tools/manifest-lint/manifest-lint.py`); the lint also checks that no
package references a DI container or the bus and that the changelog's top entry matches `version`. The package README
template is `Tools/package-readme/README.template.md`.

## Pinning from a host

In the host's `Packages/manifest.json`, pin a package on its tag, never on a branch:

```json
{
  "dependencies": {
    "com.biome.eventbus": "https://github.com/martynovdmytro88/biome-core-modules.git?path=/Packages/com.biome.eventbus#eventbus/v0.1.3",
    "com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#2.5.11"
  },
  "testables": ["com.biome.eventbus"]
}
```

- **List every package yourself.** UPM does not resolve transitive git dependencies, so a host lists each `com.biome.*`
  package it needs along with their dependencies, UniTask included. Check versions against each `package.json`.
- **`testables`:** a package's test assemblies stay out of the Test Runner, and out of reach of the host's own test
  assemblies, until the package is listed there.
- **Credentials:** the repository is private, so the machine and CI need a git credential helper holding a GitHub token.
  Unity does not prompt for a login. Never put a token in the URL: the manifest is committed.

## Local development

To edit a package in place from a host, pin it to the local clone for the time being:

```json
"com.biome.eventbus": "file:../../../biome-core-modules/Packages/com.biome.eventbus"
```

The path is relative to the host's `Packages/` folder. Move the pin back to a tag before committing the host.

## Versions and tags

- Each package has its own SemVer version in `package.json` and its own tag: `<module>/vX.Y.Z`, for example `eventbus/v0.1.3`.
- A breaking contract change is a major version.
- A contract change means an edit in the package, an entry in its `Documentation~/CHANGELOG.md` and a new tag. Hosts then move their pins.

## Default utilities

`Assets/BiomeUtils/` is the source of the default utilities: the callable layer, `create_module`, `create_game_state` (a thin
wrapper over the game-state generator of `com.biome.gamestates`) and their templates. It is not a package: a host owns its copy under `Assets/BiomeUtils/` and may adapt it, so a later fix here reaches a
host only by copying again. The tag `utils/vX.Y.Z` marks the version a copy was taken from.

- **A host's copy:** the whole of `Commands/`, `Templates/`, `Tests/` with the first module; `GameStates/` with `com.biome.gamestates`.
- **The one host file:** `biome-utils.json`, filled from `biome-utils.json.txt` with the host's `{project-name}` and `{asmdef-root}`.
- **Dependencies:** `com.unity.pipeline` and `com.unity.inputsystem` in the host's manifest. The pipeline package does not
  declare the second one, yet needs it when the project's active input handling includes the Input System.

## Authoring project

The repository root is also a Unity project (`6000.6.11f1`). Open it to compile the packages and the utilities and run their
suites in the Test Runner without a host. The packages are embedded here, so `Packages/manifest.json` has no `com.biome.*`
entries and no `testables`. Its host layers (installers, mock installers, the bus bridges, installer tests) live under
`Assets/App/Modules/`.

## App template

`Assets/App/` is this project's own composition root and the neutral template a host copies. It is not a package: a host owns
its copy, and a later change here reaches a host only by copying again. The tag `app/vX.Y.Z` marks the version a copy was
taken from. `Assets/App/README.md` lists what is copied as is, where a host writes and what the scaffolder substitutes.
