using System;
using System.IO;
using NUnit.Framework;

namespace Biome.GameStates.Editor.Tests.Generator
{
    /// <summary>The state generator core: the templates it finds, the rendered text, the id rule and the writes.</summary>
    [TestFixture]
    public sealed class GameStateGeneratorCoreTests
    {
        private const string TempRoot = "Temp/GameStateGeneratorCoreTests";
        private const string Namespace = "Sample.App";

        [TearDown]
        public void TearDown()
        {
            var absolute = GameStateGenerator.Absolute(TempRoot);
            if (Directory.Exists(absolute))
            {
                Directory.Delete(absolute, true);
            }
        }

        [Test]
        public void TemplatesPath_ResolvesToThePackageTemplates()
        {
            var path = GameStateGenerator.TemplatesPath;

            Assert.That(path, Is.Not.Null);
            Assert.That(File.Exists(Path.Combine(path, GameStateGenerator.StateTemplate)), path);
            Assert.That(File.Exists(Path.Combine(path, GameStateGenerator.InstallerTemplate)), path);
        }

        [Test]
        public void Render_Template_ReplacesEveryToken()
        {
            var state = Render(GameStateGenerator.StateTemplate);
            var installer = Render(GameStateGenerator.InstallerTemplate);

            StringAssert.DoesNotContain("{{", state);
            StringAssert.DoesNotContain("{{", installer);
            StringAssert.Contains("namespace " + Namespace, state);
            StringAssert.Contains("public sealed class DemoState : GameStateBase", state);
            StringAssert.Contains("protected override UniTask OnEnter(CancellationToken ct)", state);
            StringAssert.Contains("protected override UniTask OnStateLoaded(CancellationToken ct)", state);
            StringAssert.Contains("public sealed class DemoStateInstaller : StateInstallerBase", installer);
            StringAssert.Contains("<see cref=\"DemoState\"/>", installer);
        }

        [Test]
        public void IsValidStateId_BadIds_AreRejected()
        {
            Assert.IsTrue(GameStateGenerator.IsValidStateId("Menu"));
            Assert.IsTrue(GameStateGenerator.IsValidStateId("Level2"));
            Assert.IsFalse(GameStateGenerator.IsValidStateId(null));
            Assert.IsFalse(GameStateGenerator.IsValidStateId(string.Empty));
            Assert.IsFalse(GameStateGenerator.IsValidStateId("menu"));
            Assert.IsFalse(GameStateGenerator.IsValidStateId("2Menu"));
            Assert.IsFalse(GameStateGenerator.IsValidStateId("Main Menu"));
            Assert.IsFalse(GameStateGenerator.IsValidStateId("Main.Menu"));
        }

        [Test]
        public void Generate_WritesTheStateAndInstallerPair()
        {
            var folder = TempRoot + "/Demo";

            var created = GameStateGenerator.Generate("Demo", Namespace, folder);

            Assert.That(created, Is.EqualTo(new[] { folder + "/DemoState.cs", folder + "/DemoStateInstaller.cs" }));
            StringAssert.Contains("class DemoState : GameStateBase", File.ReadAllText(GameStateGenerator.Absolute(created[0])));
            StringAssert.Contains("class DemoStateInstaller", File.ReadAllText(GameStateGenerator.Absolute(created[1])));
        }

        [Test]
        public void Generate_ExistingFolderOrBadInput_RefusesAndKeepsContent()
        {
            var absolute = GameStateGenerator.Absolute(TempRoot);
            Directory.CreateDirectory(absolute);
            var marker = Path.Combine(absolute, "Keep.txt");
            File.WriteAllText(marker, "keep");

            Assert.Throws<InvalidOperationException>(() => GameStateGenerator.Generate("Demo", Namespace, TempRoot));
            Assert.Throws<ArgumentException>(() => GameStateGenerator.Generate("bad id", Namespace, TempRoot + "/X"));
            Assert.Throws<ArgumentException>(() => GameStateGenerator.Generate("Demo", " ", TempRoot + "/X"));

            Assert.AreEqual("keep", File.ReadAllText(marker));
            Assert.AreEqual(1, Directory.GetFileSystemEntries(absolute).Length);
        }

        private static string Render(string templateName)
        {
            var path = Path.Combine(GameStateGenerator.TemplatesPath, templateName);
            return GameStateGenerator.Render(File.ReadAllText(path), "Demo", Namespace);
        }
    }
}
