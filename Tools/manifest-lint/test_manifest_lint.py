#!/usr/bin/env python3
"""The lint's own tests: a good fixture passes, each broken fixture fails on its rule. No third-party module."""
import importlib.util
import json
import os
import shutil
import sys
import tempfile
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("manifest_lint", os.path.join(HERE, "manifest-lint.py"))
lint = importlib.util.module_from_spec(spec)
spec.loader.exec_module(lint)

GOOD_MANIFEST = {
    "manifest-version": 1,
    "register": [
        {"faces": ["IFoo", "IFooReader"], "impl": "Foo", "lifetime": "singleton"},
        {"faces": ["IFooNotifications"], "impl": "FooNotifications", "lifetime": "singleton", "overridable": True},
        {"faces": ["IFoo"], "factory": "FooFactory.Create", "lifetime": "singleton"},
        {"open-generic": {"face": "IBox<>", "impl": "Box<>"}},
    ],
    "inputs": [{"type": "FooConfig", "optional": True}],
    "collects": ["IFooPart"],
    "contributes": [],
    "needs": {"services": [], "capabilities": ["collection", "open-generic"]},
}

CODE = """
namespace Biome.Foo
{
    public interface IFooReader { int Get(); }
    public interface IFoo : IFooReader { }   // IFoo extends the reader
    public interface IFooNotifications { }
    public interface IFooPart { }
    public interface IBox<T> { }
    public sealed class FooConfig { }
    public class Foo : IFoo { public virtual int Get() => 1; }
    public class FooNotifications : IFooNotifications { }
    public class Box<T> : IBox<T> where T : class { }
    public static class FooFactory { public static IFoo Create(FooConfig config = null) => new Foo(); }
}
"""


class ManifestLintTests(unittest.TestCase):
    def setUp(self):
        self.dir = tempfile.mkdtemp()
        self.schema = lint.read_json(lint.SCHEMA_PATH)

    def tearDown(self):
        shutil.rmtree(self.dir)

    def make(self, name="com.biome.foo", manifest=GOOD_MANIFEST, code=CODE, deps=None, version="1.0.0",
             changelog="# CHANGELOG\n\n## [1.0.0] — 2026-11-29\n\n### Added\n\n- x\n", asmdef_refs=()):
        root = os.path.join(self.dir, name)
        os.makedirs(os.path.join(root, "Runtime"))
        os.makedirs(os.path.join(root, "Documentation~"))
        pkg = {"name": name, "version": version, "dependencies": deps or {}}
        if manifest is not None:
            pkg["biome"] = manifest
        with open(os.path.join(root, "package.json"), "w") as f:
            json.dump(pkg, f)
        with open(os.path.join(root, "Runtime", "Foo.cs"), "w") as f:
            f.write(code)
        with open(os.path.join(root, "Runtime", "Biome.Foo.asmdef"), "w") as f:
            json.dump({"name": "Biome.Foo", "references": list(asmdef_refs)}, f)
        with open(os.path.join(root, "Documentation~", "README.md"), "w") as f:
            f.write("# com.biome.foo\n")
        if changelog is not None:
            with open(os.path.join(root, "Documentation~", "CHANGELOG.md"), "w") as f:
                f.write(changelog)
        return name

    def run_lint(self, name):
        return lint.lint_package(name, self.dir, self.schema, {})

    def rules(self, name):
        return sorted({line.split(" ")[2] for line in self.run_lint(name)})

    def test_good_package_passes(self):
        self.assertEqual(self.run_lint(self.make()), [])

    def test_missing_section_fails_m1(self):
        self.assertEqual(self.rules(self.make(manifest=None)), ["M1"])

    def test_unknown_key_fails_m1(self):
        m = dict(GOOD_MANIFEST, extra=1)
        self.assertEqual(self.rules(self.make(manifest=m)), ["M1"])

    def test_unknown_capability_fails_m1(self):
        m = dict(GOOD_MANIFEST, needs={"services": [], "capabilities": ["tick"]})
        self.assertEqual(self.rules(self.make(manifest=m)), ["M1"])

    def test_undeclared_type_fails_m2(self):
        m = dict(GOOD_MANIFEST, collects=["IMissing"])
        self.assertEqual(self.rules(self.make(manifest=m)), ["M2"])

    def test_impl_not_implementing_face_fails_m3(self):
        m = dict(GOOD_MANIFEST, register=[{"faces": ["IFooPart"], "impl": "Foo"}])
        self.assertEqual(self.rules(self.make(manifest=m)), ["M3"])

    def test_missing_factory_method_fails_m4(self):
        m = dict(GOOD_MANIFEST, register=[{"faces": ["IFoo"], "factory": "FooFactory.Build"}])
        self.assertEqual(self.rules(self.make(manifest=m)), ["M4"])

    def test_service_from_a_package_not_depended_on_fails_m5(self):
        m = dict(GOOD_MANIFEST, needs={"services": [{"face": "IBar", "package": "com.biome.bar"}], "capabilities": []})
        self.assertEqual(self.rules(self.make(manifest=m)), ["M5"])

    def test_contribution_to_a_type_the_other_module_does_not_take_fails_m6(self):
        self.make()
        m = dict(GOOD_MANIFEST, contributes=[{"package": "com.biome.foo", "into": "IFooReader", "entry": "Bar"}])
        name = self.make(name="com.biome.bar", manifest=m, code="namespace B { public sealed class Bar { } "
                         + CODE.split("{", 1)[1].rsplit("}", 1)[0] + " }")
        self.assertEqual(self.rules(name), ["M6"])

    def test_di_reference_fails_p1(self):
        self.assertEqual(self.rules(self.make(asmdef_refs=["VContainer"])), ["P1"])

    def test_bus_reference_fails_p2(self):
        self.assertEqual(self.rules(self.make(asmdef_refs=["Biome.EventBus.Abstract"])), ["P2"])

    def test_bus_dependency_fails_p2(self):
        self.assertEqual(self.rules(self.make(deps={"com.biome.eventbus": "1.0.0"})), ["P2"])

    def test_changelog_version_mismatch_fails_p3(self):
        self.assertEqual(self.rules(self.make(version="1.0.1")), ["P3"])

    def test_root_readme_fails_p4(self):
        name = self.make()
        open(os.path.join(self.dir, name, "README.md"), "w").close()
        self.assertEqual(self.rules(name), ["P4"])


if __name__ == "__main__":
    unittest.main(verbosity=1 if "-q" in sys.argv else 2)
