# di-gen

The `di` slot variant's generator: the host's installers and the App's container-bound code, from the module
registration manifests (the `biome` section of each package's `package.json`, see `Tools/manifest-lint`). The packages
stay DI-free; everything here that names a container is emitted.

```bash
python3 Tools/di-gen/di-gen.py            # regenerate
python3 Tools/di-gen/di-gen.py --check    # exit 1 and a STALE line per file when the emitted code is out of date
python3 Tools/di-gen/di-gen.py --plan     # the order and the paths, nothing written
python3 Tools/di-gen/test_di_gen.py       # the generator's own tests (the last one: this repository is up to date)
```

Options: `--root DIR` (the host root; default this repository) · `--host FILE` (default `<root>/Assets/App/di.json`) ·
`--packages-dir DIR` (read every package from `DIR/<name>/` and nowhere else).

Last line `DI-GEN OK <n> files` (exit 0) · `DI-GEN STALE <k> files` (exit 1) · `DI-GEN REFUSE <package>: <reason>` (exit 2).

## Input — the host composition (`Assets/App/di.json`)

| Key | Meaning |
|---|---|
| `variant` | the variant folder beside the script (`vcontainer`; Zenject and `none` when a real project comes) |
| `modules` | the plugged modules; the host's order is the tie-break of the sort. A package by its name (`com.biome.configs`), a host module by its path relative to the host root (`Assets/Marauders/Modules/Input`) |
| `installers` · `app` · `app-tests` | where the module installers (`{Module}` substituted), the App code and the registration test go |
| `inputs` | a C# expression per host input type (`inputs.X` reads the App's `AppInputs`); an optional input may be `null` |
| `overrides` | a face → a host type registered in place of an `overridable` default (the bus bridges of the notification ports) |
| `profiles` | the App profile ids the registration test builds |

## Where a module is read from

- **A package** (`com.biome.<x>`): `<root>/Packages/<name>/` (embedded), else the one `<root>/Library/PackageCache/<name>@*/`
  (a git or registry dependency, as a host such as Marauders consumes the packages; zero or several matches refuse by
  name). `--packages-dir DIR` overrides both: `DIR/<name>/` only.
- **A host module** (an entry with a `/`): `<root>/<path>/`, the module folder of the host's own module. It carries a
  `package.json` there with the same `biome` section as a package (the one manifest form; `Tools/manifest-lint` checks
  it by the same path) and its `Runtime/` asmdef names the module (`Biome.Input` → `Input`). A `needs.services`
  `package` may name it by its path or by its `package.json` `name`.

## What it does

1. **Reads** each plugged package: the manifest, the namespaces of the types its C# declares (outside `Tests/` and `~`
   folders), the signatures of its static factories, the module name from the `Runtime` asmdef (`Biome.<Module>`).
2. **Checks the capabilities** of every module against the variant (`<variant>/variant.json`): a module needing one the
   variant lacks is refused by name.
3. **Sorts** the modules topologically by `needs.services` (a service of a package that is not plugged, or a cycle, is
   refused by name); ties keep the host's order.
4. **Emits**, per module, `<Module>Installer` (`IInstaller`): the host inputs as constructor parameters (a required
   class input null-checked) and registered as their type; each `register` entry — an `impl` the container constructs, a
   `factory` called with the module's inputs, its `collects` (`IReadOnlyList<T>`; optional → `TryResolve`) and the other
   parameters resolved (a parameter with a default is left to it), an `open-generic`, or the host's override; faces of
   one entry are one instance. Beside it the variant's adapter templates of that module (`modules/<package>/`). The
   inputs a template registers itself are the variant's `provides` (GameStates: `IStateScopeFactory`, the child scopes).
5. **Emits** the App side: the variant's `app/` templates (the VContainer `AppProfileScope` implementing `IAppScope`,
   `GameScope`, `AppStatesInstaller`, the assembly) and `AppModules` (the installers in order over `AppInputs`). The
   App asmdefs (`app/` and `app-tests/`) keep only their own references (App, container, test runner); the module
   references are emitted, per plugged module in order: its `Runtime` asmdef and that asmdef's references, then the
   asmdef in the host's installers folder with its references (`<Runtime>.Installers` while that folder has none) — so
   a host module is referenced the same way as a package.
6. **Emits** the registration test: for each profile it builds the profile's composition into a container and resolves
   every face of every module (one instance per entry, singletons stable), every open generic closed over a probe and
   every host input — the fact that the host met each module's contract, not the behaviour. The behaviour stays with the
   packages' contract tests and the App's tests.

A lambda factory that data cannot express is a module's DI-free creation point (`GameStatesFactory.CreateMachine`,
`ConfigsFactory.Create`), named by the manifest as its `factory`.

## The VContainer variant

`vcontainer/variant.json` — capabilities `collection` · `open-generic` · `child-scope` · `scoped-disposal`.
Notes: `RegisterInstance` registers by the instance's concrete type unless `.As<T>()` is given, so an input is always
registered `.As<T>()` (a concrete twin registration of the same object then collides in VContainer's registry — the
registration test caught exactly that; the App no longer registers the descriptors by their concrete type). A struct
input (`LocalStoreLimits`) goes to the factory only and is not registered.
