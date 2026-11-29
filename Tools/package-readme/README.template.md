<!--
The package README template — `Documentation~/README.md` of every `com.biome.<module>` package.
Fill each {{…}}; drop a section marked (optional) when the module has nothing for it; keep the order.
The README describes the module "in a vacuum": no host names, no container types, no project specifics.
-->
# com.biome.{{module}}

## Purpose

{{What the module does, in two to five sentences: its one job, its unit of work, its threading rule.}}

## Layers

Every namespace equals its asmdef `name` (`rootNamespace` equals `name` too).

- `Biome.{{Module}}.Abstract` (`Abstract/`, refs {{…}}, engine-free) — the contract: {{interfaces · value types}}.
- `Biome.{{Module}}.Data` (`Data/`, refs {{…}}) — {{…}}.
- `Biome.{{Module}}.Config` (`Config/`) — {{…}}. (optional)
- `Biome.{{Module}}.Events` (`Events/`, refs `System` and `Data` only) — the notification payloads. (optional)
- `Biome.{{Module}}` (`Runtime/`) — the base implementation: {{public types · the factory}}.
- `Biome.{{Module}}.Editor` (`Editor/`, Editor-only) — {{component tooling}}. (optional)
- `Biome.{{Module}}.Fakes` (`Fakes/`, Editor-only, not auto-referenced) — {{the fakes}}.

The package references no DI container and no event bus.

## The base implementation — take, derive or replace

{{The public base class(es) and which members are `virtual`; what a project typically overrides; the factory (if any)
and its default backend.}} A project takes the base as is, derives from it and overrides what it needs, or registers its
own implementation of the same interface (a decorator, an adapter).

```csharp
{{a short derive example}}
```

## Notifications port (optional)

The module never publishes to a bus. It reports through `{{IPort}}` (`Abstract`); the default `{{Port}}` (`Runtime`)
raises plain C# events, so a host without a bus subscribes to them and needs nothing more. A host with a bus writes the
bridge — a few lines implementing the port — and registers it in place of the default:

```csharp
{{the bridge example: implements the port, publishes the Events payloads to the host's bus}}
```

## Registration manifest

The `biome` section of `package.json` is the machine-readable registration (schema and lint:
`Tools/manifest-lint/` of the repository). In words:

- **Registers:** {{each face set → impl / factory, lifetime; overridable defaults}}.
- **Host inputs:** {{values the host gives; optional ones}} — or none.
- **Collects / contributes:** {{…}} — or none.
- **Needs:** {{services of other modules}} · capabilities {{…}} — or none.

## Tests

- `Tests/Editor` (`Biome.{{Module}}.Editor.Tests`) — the abstract contract suite(s) `{{Suite}}`, run here on {{the fake}}.
- `Tests/Editor/Base` (`Biome.{{Module}}.Editor.Tests.Base`) — the same suite(s) bound to the base implementation, plus
  what only the base shows. (optional)
- `Tests/Editor/Consumer` — a consumer needs only `Abstract` and `Fakes`. (optional)

A project proves its own implementation: reference `Biome.{{Module}}.Editor.Tests` from its test assembly, derive from
the suite and override `{{Create…}}`. Requires `com.unity.test-framework` in the project (deliberately not a package
dependency). A package outside `Packages/` also needs an entry in `testables`.

## Component templates (optional)

`Templates~/` holds the text templates of the module's components and the tool that lays them: {{…}}.

## Decisions kept in code

- {{…}}

## Not in this slice (optional)

Named only; nothing here is promised.

- {{…}}
