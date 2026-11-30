#!/usr/bin/env python3
"""The di-gen self-tests: the order, the refusals and the emitted shape over small fixture packages."""
import importlib.util
import json
import os
import shutil
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location("di_gen", os.path.join(HERE, "di-gen.py"))
di_gen = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(di_gen)


def package(root, name, module, manifest, sources, folder=None, references=()):
    folder = folder or os.path.join(root, "Packages", name)
    os.makedirs(os.path.join(folder, "Runtime"))
    with open(os.path.join(folder, "package.json"), "w") as handle:
        json.dump({"name": name, "version": "1.0.0", "biome": manifest}, handle)
    with open(os.path.join(folder, "Runtime", f"Biome.{module}.asmdef"), "w") as handle:
        json.dump({"name": f"Biome.{module}", "references": list(references)}, handle)
    for file, text in sources.items():
        with open(os.path.join(folder, "Runtime", file), "w") as handle:
            handle.write(text)


def manifest(register=None, inputs=None, services=None, capabilities=None, collects=None):
    return {"manifest-version": 1, "register": register or [], "inputs": inputs or [], "collects": collects or [],
            "contributes": [], "needs": {"services": services or [], "capabilities": capabilities or []}}


def host(root, modules, **extra):
    os.makedirs(os.path.join(root, "Assets", "App"), exist_ok=True)
    data = {"variant": "vcontainer", "modules": modules, "installers": "Assets/App/Modules/{Module}/Installers",
            "app": "Assets/App/Generated", "app-tests": "Assets/App/Generated/Tests", "inputs": {}, "overrides": {},
            "profiles": ["Game"]}
    data.update(extra)
    path = os.path.join(root, "Assets", "App", "di.json")
    with open(path, "w") as handle:
        json.dump(data, handle)
    return path


def fixture(root):
    package(root, "com.biome.a", "A", manifest(register=[{"faces": ["IA"], "impl": "A", "lifetime": "singleton", "overridable": True}]),
            {"A.cs": "namespace Biome.A { public interface IA {} public class A : IA {} }"})
    package(root, "com.biome.b", "B", manifest(
        register=[{"faces": ["IB"], "factory": "BFactory.Create", "lifetime": "singleton", "overridable": False}],
        inputs=[{"type": "BLimits", "optional": False}],
        services=[{"face": "IA", "package": "com.biome.a"}]),
        {"B.cs": "namespace Biome.B { public interface IB {} public struct BLimits {} "
                 "public static class BFactory { public static IB Create(IA a, BLimits limits, int spare = 0) => null; } }"})


CASES = []


def case(fn):
    CASES.append(fn)
    return fn


@case
def order_follows_needs(root):
    fixture(root)
    order, files = di_gen.plan(root, host(root, ["com.biome.b", "com.biome.a"], inputs={"BLimits": "default"}))
    assert [p.name for p in order] == ["com.biome.a", "com.biome.b"], [p.name for p in order]
    text = files["Assets/App/Modules/B/Installers/BInstaller.cs"]
    assert "global::Biome.B.BFactory.Create(a: resolver.Resolve<global::Biome.A.IA>(), limits: bLimits)" in text, text
    assert "spare" not in text
    modules = files["Assets/App/Generated/AppModules.cs"]
    assert modules.index("AInstaller") < modules.index("BInstaller(default)")


@case
def missing_service_names_the_module(root):
    fixture(root)
    try:
        di_gen.plan(root, host(root, ["com.biome.b"], inputs={"BLimits": "default"}))
    except di_gen.Refuse as refusal:
        assert refusal.package == "com.biome.b" and "com.biome.a" in refusal.reason
        return
    raise AssertionError("no refusal")


@case
def unsupported_capability_names_the_module(root):
    fixture(root)
    package(root, "com.biome.c", "C", manifest(capabilities=["child-scope"]), {"C.cs": "namespace Biome.C { public class C {} }"})
    variant_dir = os.path.join(di_gen.HERE, "vcontainer")
    saved = di_gen.HERE
    fake = os.path.join(root, "variants")
    shutil.copytree(variant_dir, os.path.join(fake, "vcontainer"))
    with open(os.path.join(fake, "vcontainer", "variant.json"), "w") as handle:
        json.dump({"name": "vcontainer", "capabilities": ["collection"], "provides": {}}, handle)
    di_gen.HERE = fake
    try:
        di_gen.plan(root, host(root, ["com.biome.a", "com.biome.c"]))
    except di_gen.Refuse as refusal:
        assert refusal.package == "com.biome.c" and "child-scope" in refusal.reason, refusal
        return
    finally:
        di_gen.HERE = saved
    raise AssertionError("no refusal")


@case
def missing_input_value_refuses(root):
    fixture(root)
    try:
        di_gen.plan(root, host(root, ["com.biome.a", "com.biome.b"]))
    except di_gen.Refuse as refusal:
        assert refusal.package == "com.biome.b" and "BLimits" in refusal.reason
        return
    raise AssertionError("no refusal")


@case
def override_of_a_fixed_default_refuses(root):
    fixture(root)
    try:
        di_gen.plan(root, host(root, ["com.biome.a", "com.biome.b"], inputs={"BLimits": "default"}, overrides={"IB": "Host.B"}))
    except di_gen.Refuse as refusal:
        assert refusal.package == "com.biome.b" and "not overridable" in refusal.reason
        return
    raise AssertionError("no refusal")


@case
def override_replaces_the_default(root):
    fixture(root)
    _, files = di_gen.plan(root, host(root, ["com.biome.a"], overrides={"IA": "Host.Bridge"}))
    text = files["Assets/App/Modules/A/Installers/AInstaller.cs"]
    assert "builder.Register<global::Host.Bridge>(Lifetime.Singleton).As<global::Biome.A.IA>();" in text, text


HOST_MODULE = "Assets/Game/Modules/Input"


def host_module(root):
    """A host module: its own folder under Assets/ with the package.json `biome` section and a Runtime asmdef."""
    package(root, "game.input", "Input", manifest(
        register=[{"faces": ["IInput"], "impl": "InputService", "lifetime": "singleton"}],
        services=[{"face": "IA", "package": "com.biome.a"}]),
        {"Input.cs": "namespace Biome.Input { public interface IInput {} public class InputService : IInput {} }"},
        folder=os.path.join(root, *HOST_MODULE.split("/")), references=["Biome.Input.Abstract", "Unity.InputSystem"])


@case
def host_module_by_path(root):
    fixture(root)
    host_module(root)
    order, files = di_gen.plan(root, host(root, [HOST_MODULE, "com.biome.a"]))
    assert [p.name for p in order] == ["com.biome.a", HOST_MODULE], [p.name for p in order]
    text = files["Assets/App/Modules/Input/Installers/InputInstaller.cs"]
    assert "builder.Register<global::Biome.Input.InputService>(Lifetime.Singleton).As<global::Biome.Input.IInput>();" in text, text
    modules = files["Assets/App/Generated/AppModules.cs"]
    assert f'"{HOST_MODULE}",' in modules and "global::Biome.Input.Installers.InputInstaller()" in modules, modules
    tests = files["Assets/App/Generated/Tests/AppRegistrationTests.cs"]
    assert "Face<global::Biome.Input.IInput>" in tests


@case
def host_module_without_package_json_refuses(root):
    fixture(root)
    os.makedirs(os.path.join(root, *HOST_MODULE.split("/")))
    try:
        di_gen.plan(root, host(root, ["com.biome.a", HOST_MODULE]))
    except di_gen.Refuse as refusal:
        assert refusal.package == HOST_MODULE and "package.json" in refusal.reason, refusal
        return
    raise AssertionError("no refusal")


@case
def package_cache_resolve(root):
    fixture(root)
    cache = os.path.join(root, "Library", "PackageCache")
    os.makedirs(cache)
    shutil.move(os.path.join(root, "Packages", "com.biome.a"), os.path.join(cache, "com.biome.a@0a1b2c3d4e5f"))
    order, files = di_gen.plan(root, host(root, ["com.biome.b", "com.biome.a"], inputs={"BLimits": "default"}))
    assert [p.name for p in order] == ["com.biome.a", "com.biome.b"]
    assert order[0].dir == os.path.join(cache, "com.biome.a@0a1b2c3d4e5f"), order[0].dir
    assert "Assets/App/Modules/A/Installers/AInstaller.cs" in files
    # an embedded package wins over the cache
    shutil.copytree(os.path.join(cache, "com.biome.a@0a1b2c3d4e5f"), os.path.join(root, "Packages", "com.biome.a"))
    order, _ = di_gen.plan(root, host(root, ["com.biome.a"]))
    assert order[0].dir == os.path.join(root, "Packages", "com.biome.a"), order[0].dir
    # two cache entries of one name refuse by name
    shutil.move(os.path.join(root, "Packages", "com.biome.a"), os.path.join(cache, "com.biome.a@ffff"))
    try:
        di_gen.plan(root, host(root, ["com.biome.a"]))
    except di_gen.Refuse as refusal:
        assert refusal.package == "com.biome.a" and "2 matches" in refusal.reason, refusal
    else:
        raise AssertionError("no refusal on two cache matches")
    # --packages-dir reads every package from that folder only
    explicit = os.path.join(root, "Elsewhere")
    shutil.copytree(os.path.join(cache, "com.biome.a@ffff"), os.path.join(explicit, "com.biome.a"))
    order, _ = di_gen.plan(root, host(root, ["com.biome.a"]), explicit)
    assert order[0].dir == os.path.join(explicit, "com.biome.a"), order[0].dir
    try:
        di_gen.plan(root, host(root, ["com.biome.a", "com.biome.b"], inputs={"BLimits": "default"}), explicit)
    except di_gen.Refuse as refusal:
        assert refusal.package == "com.biome.b", refusal
    else:
        raise AssertionError("--packages-dir fell back past its folder")


@case
def emitted_asmdef_references(root):
    fixture(root)
    host_module(root)
    installers = os.path.join(root, "Assets", "App", "Modules", "Input", "Installers")
    os.makedirs(installers)
    with open(os.path.join(installers, "Game.Input.Installers.asmdef"), "w") as handle:
        json.dump({"name": "Game.Input.Installers", "references": ["Biome.Input", "Biome.Input.Config", "VContainer"]}, handle)
    _, files = di_gen.plan(root, host(root, ["com.biome.a", HOST_MODULE]))
    for path, own in (("Assets/App/Generated/Biome.App.Generated.asmdef", ["Biome.App", "VContainer", "UniTask"]),
                      ("Assets/App/Generated/Tests/Biome.App.Generated.Tests.asmdef",
                       ["Biome.App", "Biome.App.Generated", "VContainer", "UnityEngine.TestRunner", "UnityEditor.TestRunner"])):
        refs = json.loads(files[path])["references"]
        expected = own + ["Biome.A", "Biome.A.Installers", "Biome.Input", "Biome.Input.Abstract", "Unity.InputSystem",
                          "Game.Input.Installers", "Biome.Input.Config"]
        assert refs == expected, (path, refs)
        assert not any(r.startswith("Biome.B") for r in refs), refs


@case
def emitted_namespace_is_the_asmdef_name(root):
    fixture(root)
    _, files = di_gen.plan(root, host(root, ["com.biome.a"]))
    asmdefs = {os.path.dirname(path): json.loads(text)
               for path, text in files.items() if path.endswith(".asmdef")}
    checked = 0
    for path, text in files.items():
        if not path.endswith(".cs") or os.path.dirname(path) not in asmdefs:
            continue
        asmdef = asmdefs[os.path.dirname(path)]
        assert asmdef["rootNamespace"] == asmdef["name"], (path, asmdef["rootNamespace"])
        namespaces = [line.split()[1] for line in text.splitlines() if line.startswith("namespace ")]
        assert all(ns == asmdef["name"] for ns in namespaces), (path, namespaces, asmdef["name"])
        checked += bool(namespaces)
    assert checked >= 5, checked


@case
def the_repository_is_up_to_date(root):
    repo = os.path.dirname(os.path.dirname(HERE))
    assert di_gen.main(["--check", "--root", repo]) == 0


def main():
    failed = 0
    for fn in CASES:
        root = tempfile.mkdtemp()
        try:
            fn(root)
            print(f"OK {fn.__name__}")
        except Exception as error:  # noqa: BLE001 — a self-test reports every failure
            failed += 1
            print(f"FAIL {fn.__name__}: {error}")
        finally:
            shutil.rmtree(root)
    print(f"DI-GEN SELFTEST {'OK' if not failed else 'FAIL'} {len(CASES) - failed}/{len(CASES)}")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
