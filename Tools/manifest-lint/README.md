# manifest-lint

Checks every `com.biome.*` package of `Packages/`: its registration manifest (the `biome` section of `package.json`)
against the schema and the package's code, and the package rules the manifest rests on.

```bash
python3 Tools/manifest-lint/manifest-lint.py                 # every package
python3 Tools/manifest-lint/manifest-lint.py com.biome.configs
python3 Tools/manifest-lint/manifest-lint.py --root ../host Assets/Marauders/Modules/Input   # a host module by path
python3 Tools/manifest-lint/test_manifest_lint.py            # the lint's own tests
```

A **host module** (a module of the host's own `Assets/`, not a package) is named by its path relative to the host root
(`--root`, default the parent of `--packages`; a `--root` alone reads the packages from `<root>/Packages`). Its `package.json` sits in the module folder with the same `biome`
section as a package; every rule applies except P3 · P4 (the package layout). Another package it depends on is read
from `--packages`, else from the one `<root>/Library/PackageCache/<name>@*` (a git dependency).

Last line `MANIFEST-LINT OK <n> packages` (exit 0) or `MANIFEST-LINT FAIL <k> findings` (exit 1), one
`FAIL <package> <rule>: <problem>` line per finding before it.

## The manifest

`biome-manifest.schema.json` is the schema (JSON Schema draft-07; the lint validates the subset it uses with no
third-party module). Type names are the simple C# names declared in the package (`IConfig<>` for an open generic).

| Key | Meaning | Host obligation |
|---|---|---|
| `register[]` | `faces` of one instance + `impl` (the container constructs it) or `factory` (`Class.Method`, a static method with no DI types) · `lifetime` · `overridable` (the host may register its own implementation in place of this default); or `open-generic: { face, impl }` | — |
| `inputs[]` | values the host gives: `{ type, optional }` | `host-input` |
| `collects[]` | interfaces whose every registration the module receives | `collection` |
| `contributes[]` | an entry into another module's registry: `{ package, into, entry }` | `registry-entry` |
| `needs.services[]` | a service of another module: `{ face, package }` | `service-from` |
| `needs.capabilities[]` | `collection` · `open-generic` · `child-scope` · `scoped-disposal` | the container |

The vocabulary is closed: a new key or capability is added only as a decision.

## Rules

| Rule | Checks |
|---|---|
| M1 schema | the section exists and conforms to the schema |
| M2 types | every named type is declared in the package (a face, an input or a collected type may come from a dependency; a `needs.services` face from the named package) |
| M3 implements | an `impl` implements every one of its faces, through its base types; an open generic's impl implements its face |
| M4 factory | a service entry has `impl` or `factory`; a `factory` names a static method of a class of the package |
| M5 needs | a `needs.services` package is a dependency in `package.json` |
| M6 contributes | the target type is listed in the other module's `collects` or `inputs` |
| P1 no-di | no asmdef references a DI container (VContainer · Zenject · Reflex); no source file uses one |
| P2 no-bus | outside `com.biome.eventbus`: no asmdef references `Biome.EventBus*`, `package.json` does not depend on it |
| P3 changelog | `Documentation~/CHANGELOG.md` exists; its top `## [x.y.z]` entry equals `version` |
| P4 layout | `Documentation~/README.md` exists; no `README.md`, `CHANGELOG.md` or `CHANGELOG/` at the package root |

The code is read from the package's `.cs` files outside `Tests/` and `~` folders, comments and strings stripped; a type
is matched by its simple name and generic arity. What the lint cannot see (a type built by reflection, a partial
declaration split oddly) shows when the generated installer compiles in the host.
