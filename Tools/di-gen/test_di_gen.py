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


def package(root, name, module, manifest, sources):
    folder = os.path.join(root, "Packages", name)
    os.makedirs(os.path.join(folder, "Runtime"))
    with open(os.path.join(folder, "package.json"), "w") as handle:
        json.dump({"name": name, "version": "1.0.0", "biome": manifest}, handle)
    with open(os.path.join(folder, "Runtime", f"Biome.{module}.asmdef"), "w") as handle:
        json.dump({"name": f"Biome.{module}"}, handle)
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
