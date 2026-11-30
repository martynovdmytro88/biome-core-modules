#!/usr/bin/env python3
"""manifest-lint — checks the `biome` section of each package.json against the package's code.

Usage:
    python3 Tools/manifest-lint/manifest-lint.py [--packages DIR] [--root DIR] [PACKAGE | HOST-MODULE-PATH ...]

With no PACKAGE every `com.biome.*` folder under --packages (default: Packages/ beside Tools/) is checked.
A host module is named by its path relative to the host root (--root, default: the parent of --packages; a --root
alone sets --packages to <root>/Packages), e.g.
`Assets/Marauders/Modules/Input`: its `package.json` sits in the module folder with the same `biome` section; the
package-layout rules P3 · P4 do not apply to it. Another package is read from --packages, else from the one
`<root>/Library/PackageCache/<name>@*`.
Prints one `FAIL <package> <rule>: <problem>` line per finding and a last line
`MANIFEST-LINT OK <n> packages` or `MANIFEST-LINT FAIL <k> findings`; exit 0 / 1 (2 on a usage error).

Rules (Tools/manifest-lint/README.md):
  M1 schema       the section exists and conforms to biome-manifest.schema.json
  M2 types        every named type is declared in the package (or, for another module's type, in that package)
  M3 implements   an `impl` implements every one of its faces; an open generic's impl implements its face
  M4 factory      a `factory` names a static method of a class of the package; a service entry has impl or factory
  M5 needs        a `needs.services` package is a dependency of this package
  M6 contributes  a `contributes` target is listed in the other module's `collects` or `inputs`
  P1 no-di        no asmdef of the package references a DI container; no source file uses one
  P2 no-bus       outside com.biome.eventbus no asmdef references the bus and package.json does not depend on it
  P3 changelog    Documentation~/CHANGELOG.md exists and its top `## [x.y.z]` entry equals `version`
  P4 layout       Documentation~/README.md exists; no README.md, CHANGELOG.md or CHANGELOG/ at the package root
"""
import glob
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
SCHEMA_PATH = os.path.join(HERE, "biome-manifest.schema.json")
DI_ASSEMBLIES = ("VContainer", "Zenject", "Reflex", "Extenject")
DI_USINGS = re.compile(r"^\s*using\s+(VContainer|Zenject|Reflex)\b", re.M)
BUS_PACKAGE = "com.biome.eventbus"
BUS_ASSEMBLY = re.compile(r"^Biome\.EventBus(\.|$)")
DECL = re.compile(
    r"\b(?:class|interface|struct|record|enum)\s+([A-Za-z_]\w*)\s*(<[^>{]*>)?\s*(?::\s*([^{]+?))?\s*(?:\bwhere\b[^{]*)?\{",
    re.S,
)
STATIC_METHOD = r"\bstatic\b[^;{{=]*\b{name}\s*(<[^>]*>)?\s*\("
CHANGELOG_ENTRY = re.compile(r"^## \[(\d+\.\d+\.\d+)\]", re.M)


# ---- a minimal JSON Schema subset (type · enum · required · properties · additionalProperties · items · minItems) ----

def _type_ok(value, expected):
    return {
        "object": isinstance(value, dict),
        "array": isinstance(value, list),
        "string": isinstance(value, str),
        "boolean": isinstance(value, bool),
        "integer": isinstance(value, int) and not isinstance(value, bool),
    }[expected]


def validate(value, schema, path, out):
    expected = schema.get("type")
    if expected and not _type_ok(value, expected):
        out.append(f"{path}: expected {expected}")
        return
    if "enum" in schema and value not in schema["enum"]:
        out.append(f"{path}: {value!r} is not one of {schema['enum']}")
    if isinstance(value, dict):
        for key in schema.get("required", []):
            if key not in value:
                out.append(f"{path}: missing '{key}'")
        props = schema.get("properties", {})
        for key, item in value.items():
            if key in props:
                validate(item, props[key], f"{path}.{key}", out)
            elif schema.get("additionalProperties") is False:
                out.append(f"{path}: unknown key '{key}'")
    if isinstance(value, list):
        if len(value) < schema.get("minItems", 0):
            out.append(f"{path}: needs at least {schema['minItems']} item(s)")
        if "items" in schema:
            for i, item in enumerate(value):
                validate(item, schema["items"], f"{path}[{i}]", out)


# ---- the package's code -----------------------------------------------------------------------------------------

def _strip_comments(text):
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    text = re.sub(r"//[^\n]*", "", text)
    return re.sub(r'@?"(?:\\.|[^"\\])*"', '""', text)


def _split_top(text):
    parts, depth, cur = [], 0, ""
    for ch in text:
        if ch == "<":
            depth += 1
        elif ch == ">":
            depth -= 1
        if ch == "," and depth == 0:
            parts.append(cur)
            cur = ""
        else:
            cur += ch
    parts.append(cur)
    return [p.strip() for p in parts if p.strip()]


def type_key(name):
    """`IConfig<>` / `IConfig<T>` / `Biome.X.IConfig<T>` -> `IConfig`1`; `Foo` -> `Foo`."""
    name = name.strip()
    m = re.match(r"^(?:[\w]+\.)*([A-Za-z_]\w*)\s*(?:<(.*)>)?$", name, re.S)
    if not m:
        return name
    base, args = m.group(1), m.group(2)
    if args is None:
        return base
    return f"{base}`{len(_split_top(args)) if args.strip() else args.count(',') + 1}"


class Code:
    """Type declarations (name -> base list) and the raw text of the non-test sources of one package."""

    def __init__(self, root):
        self.types = {}
        self.sources = {}
        for dirpath, dirnames, filenames in os.walk(root):
            rel = os.path.relpath(dirpath, root)
            first = rel.split(os.sep)[0]
            dirnames[:] = [d for d in dirnames if not d.endswith("~") and not d.startswith(".")]
            if first == "Tests":
                continue
            for name in filenames:
                if not name.endswith(".cs"):
                    continue
                path = os.path.join(dirpath, name)
                with open(path, encoding="utf-8-sig") as f:
                    text = _strip_comments(f.read())
                self.sources[path] = text
                for m in DECL.finditer(text):
                    key = type_key(m.group(1) + (m.group(2) or ""))
                    bases = [type_key(b) for b in _split_top(m.group(3) or "")]
                    self.types.setdefault(key, []).extend(bases)

    def has(self, name):
        return type_key(name) in self.types

    def has_static_method(self, cls, method):
        pattern = re.compile(STATIC_METHOD.format(name=re.escape(method)))
        decl = re.compile(r"\bclass\s+" + re.escape(cls) + r"\b")
        return any(decl.search(t) and pattern.search(t) for t in self.sources.values())


def implements(impl, face, codes):
    seen, todo, target = set(), [type_key(impl)], type_key(face)
    while todo:
        cur = todo.pop()
        if cur == target:
            return True
        if cur in seen:
            continue
        seen.add(cur)
        for code in codes:
            todo.extend(code.types.get(cur, []))
    return False


# ---- the checks ---------------------------------------------------------------------------------------------------

def read_json(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def is_host_module(name):
    """A host module is named by its path relative to the host root (`Assets/.../Modules/Input`)."""
    return "/" in name


def package_dir(packages_dir, package, host_root=None):
    """The folder of a package: `<packages_dir>/<name>`, else the one `<host_root>/Library/PackageCache/<name>@*`."""
    folder = os.path.join(packages_dir, package)
    if os.path.isdir(folder):
        return folder
    if host_root:
        hits = [h for h in glob.glob(os.path.join(host_root, "Library", "PackageCache", glob.escape(package) + "@*"))
                if os.path.isfile(os.path.join(h, "package.json"))]
        if len(hits) == 1:
            return hits[0]
    return None


def lint_package(name, packages_dir, schema, cache, host_root=None):
    host_root = host_root or os.path.dirname(os.path.abspath(packages_dir))
    host_module = is_host_module(name)
    root = os.path.join(host_root, *name.split("/")) if host_module else package_dir(packages_dir, name, host_root)
    findings = []
    if root is None or not os.path.isfile(os.path.join(root, "package.json")):
        return [f"FAIL {name} M1 schema: no package.json" + (" in the host module folder" if host_module else "")]

    def fail(rule, problem):
        findings.append(f"FAIL {name} {rule}: {problem}")

    pkg = read_json(os.path.join(root, "package.json"))
    deps = pkg.get("dependencies", {})

    def code_of(package, folder=None):
        if package not in cache:
            cache[package] = Code(folder or package_dir(packages_dir, package, host_root))
        return cache[package]

    code = code_of(name, root)
    dep_codes = [code] + [code_of(d) for d in deps if d.startswith("com.biome.") and package_dir(packages_dir, d, host_root)]

    # P1 / P2 — the asmdefs and the sources
    for dirpath, dirnames, filenames in os.walk(root):
        dirnames[:] = [d for d in dirnames if not d.endswith("~") and not d.startswith(".")]
        for fn in filenames:
            path = os.path.join(dirpath, fn)
            rel = os.path.relpath(path, root)
            if fn.endswith(".asmdef"):
                refs = read_json(path).get("references", [])
                for ref in refs:
                    if any(ref == a or ref.startswith(a + ".") for a in DI_ASSEMBLIES):
                        fail("P1 no-di", f"{rel} references {ref}")
                    if name != BUS_PACKAGE and BUS_ASSEMBLY.match(ref):
                        fail("P2 no-bus", f"{rel} references {ref}")
            elif fn.endswith(".cs"):
                with open(path, encoding="utf-8-sig") as f:
                    if DI_USINGS.search(f.read()):
                        fail("P1 no-di", f"{rel} uses a DI container")
    if name != BUS_PACKAGE and BUS_PACKAGE in deps:
        fail("P2 no-bus", f"package.json depends on {BUS_PACKAGE}")

    # P3 / P4 — Documentation~ (the package layout; a host module is no package)
    if not host_module:
        for stale in ("README.md", "CHANGELOG.md", "CHANGELOG"):
            if os.path.exists(os.path.join(root, stale)):
                fail("P4 layout", f"{stale} at the package root; it belongs in Documentation~/")
        if not os.path.isfile(os.path.join(root, "Documentation~", "README.md")):
            fail("P4 layout", "Documentation~/README.md is missing")
        changelog = os.path.join(root, "Documentation~", "CHANGELOG.md")
        if not os.path.isfile(changelog):
            fail("P3 changelog", "Documentation~/CHANGELOG.md is missing")
        else:
            with open(changelog, encoding="utf-8") as f:
                top = CHANGELOG_ENTRY.search(f.read())
            if not top:
                fail("P3 changelog", "no `## [x.y.z] — YYYY-MM-DD` entry")
            elif top.group(1) != pkg.get("version"):
                fail("P3 changelog", f"top entry {top.group(1)} != package.json version {pkg.get('version')}")

    # M1 — the schema
    manifest = pkg.get("biome")
    if manifest is None:
        fail("M1 schema", "package.json has no `biome` section")
        return findings
    problems = []
    validate(manifest, schema, "biome", problems)
    for p in problems:
        fail("M1 schema", p)
    if problems:
        return findings

    def need_type(t, where, codes=(code,), owner=name):
        if not any(c.has(t) for c in codes):
            fail("M2 types", f"{where}: type '{t}' is not declared in {owner}")
            return False
        return True

    # M2 / M3 / M4 — register
    for i, entry in enumerate(manifest["register"]):
        where = f"register[{i}]"
        og = entry.get("open-generic")
        if og:
            if entry.get("faces") or entry.get("impl") or entry.get("factory"):
                fail("M1 schema", f"{where}: an open-generic entry carries nothing else")
            ok = need_type(og["face"], where, dep_codes, "the package or its dependencies") & need_type(og["impl"], where)
            if ok and not implements(og["impl"], og["face"], dep_codes):
                fail("M3 implements", f"{where}: {og['impl']} does not implement {og['face']}")
            continue
        faces = entry.get("faces")
        if not faces:
            fail("M1 schema", f"{where}: a service entry needs `faces`")
            continue
        for face in faces:
            need_type(face, where, dep_codes, "the package or its dependencies")
        impl, factory = entry.get("impl"), entry.get("factory")
        if not impl and not factory:
            fail("M4 factory", f"{where}: needs `impl` or `factory`")
        if impl and need_type(impl, where):
            for face in faces:
                if not implements(impl, face, dep_codes):
                    fail("M3 implements", f"{where}: {impl} does not implement {face}")
        if factory:
            cls, _, method = factory.rpartition(".")
            if not cls or not code.has(cls) or not code.has_static_method(cls, method):
                fail("M4 factory", f"{where}: factory '{factory}' is not a static method of a class of the package")

    # M2 — inputs · collects
    for i, item in enumerate(manifest["inputs"]):
        need_type(item["type"], f"inputs[{i}]", dep_codes, "the package or its dependencies")
    for i, t in enumerate(manifest["collects"]):
        need_type(t, f"collects[{i}]", dep_codes, "the package or its dependencies")

    # M5 — needs.services
    for i, svc in enumerate(manifest["needs"]["services"]):
        where = f"needs.services[{i}]"
        if svc["package"] not in deps:
            fail("M5 needs", f"{where}: {svc['package']} is not a dependency in package.json")
        elif package_dir(packages_dir, svc["package"], host_root):
            need_type(svc["face"], where, (code_of(svc["package"]),), svc["package"])

    # M6 — contributes
    for i, c in enumerate(manifest["contributes"]):
        where = f"contributes[{i}]"
        need_type(c["entry"], where)
        other_dir = package_dir(packages_dir, c["package"], host_root)
        other = os.path.join(other_dir or "", "package.json")
        if not other_dir or not os.path.isfile(other):
            fail("M6 contributes", f"{where}: package {c['package']} is not in {packages_dir}")
            continue
        other_manifest = read_json(other).get("biome", {})
        targets = set(other_manifest.get("collects", [])) | {x.get("type") for x in other_manifest.get("inputs", [])}
        if c["into"] not in targets:
            fail("M6 contributes", f"{where}: {c['package']} lists '{c['into']}' in neither `collects` nor `inputs`")

    return findings


USAGE = "usage: manifest-lint.py [--packages DIR] [--root DIR] [PACKAGE | HOST-MODULE-PATH ...]"


def main(argv):
    args = list(argv)
    packages_dir = os.path.join(os.path.dirname(os.path.dirname(HERE)), "Packages")
    host_root = None
    explicit_packages = "--packages" in args
    for flag in ("--packages", "--root"):
        if flag in args:
            i = args.index(flag)
            if i + 1 >= len(args):
                print(USAGE)
                return 2
            if flag == "--packages":
                packages_dir = args[i + 1]
            else:
                host_root = os.path.abspath(args[i + 1])
            del args[i:i + 2]
    if host_root and not explicit_packages:
        packages_dir = os.path.join(host_root, "Packages")
    if any(a.startswith("-") for a in args):
        print(USAGE)
        return 2
    names = args or sorted(n for n in os.listdir(packages_dir) if n.startswith("com.biome.")
                           and os.path.isfile(os.path.join(packages_dir, n, "package.json")))
    schema = read_json(SCHEMA_PATH)
    cache, findings = {}, []
    for n in names:
        findings.extend(lint_package(n, packages_dir, schema, cache, host_root))
    for line in findings:
        print(line)
    if findings:
        print(f"MANIFEST-LINT FAIL {len(findings)} findings")
        return 1
    print(f"MANIFEST-LINT OK {len(names)} packages")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
