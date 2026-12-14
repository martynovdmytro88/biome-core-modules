using System;
using System.Collections;
using System.Threading;
using Biome.Configs.Abstract;
using Biome.Configs.Editor.Tests;
using Biome.Configs.Tests;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Biome.Configs.Editor.Tests.Base
{
    /// <summary>
    /// Binds the package's source-reader contract to the production <see cref="ResourcesConfigSource"/>, plus its own
    /// behaviour. The Resources asset is made for the fixture and removed after it; no committed asset is needed.
    /// </summary>
    [TestFixture]
    public sealed class ResourcesConfigSourceContractTests : ConfigSourceReaderContractTests<ResourcesFixtureAsset>
    {
        private const string FixtureId = "resources-fixture";
        private const string AssetName = "ConfigsFixtureAsset";
        private const string FixtureFolder = "Assets/ConfigsResourcesFixture";

        protected override ConfigSource ExistingSource => new ConfigSource(ConfigSourceKind.Resources, AssetName);

        protected override ConfigSource MissingSource => new ConfigSource(ConfigSourceKind.Resources, "NoSuchConfigsFixture");

        [OneTimeSetUp]
        public void CreateResourcesAsset()
        {
            RemoveResourcesAsset();
            AssetDatabase.CreateFolder("Assets", "ConfigsResourcesFixture");
            AssetDatabase.CreateFolder(FixtureFolder, "Resources");
            var asset = ScriptableObject.CreateInstance<ResourcesFixtureAsset>();
            asset.Id = FixtureId;
            AssetDatabase.CreateAsset(asset, FixtureFolder + "/Resources/" + AssetName + ".asset");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [OneTimeTearDown]
        public void RemoveResourcesAsset()
        {
            if (AssetDatabase.IsValidFolder(FixtureFolder))
            {
                AssetDatabase.DeleteAsset(FixtureFolder);
            }
        }

        [UnityTest]
        public IEnumerator ReadAsync_AssetOfAnotherType_Throws() => UniTask.ToCoroutine(async () =>
        {
            await BaseTestAsync.CatchAsync<InvalidOperationException>(
                async () => await CreateReader().ReadAsync<TestConfigA>(ExistingSource, CancellationToken.None));
        });

        [UnityTest]
        public IEnumerator ReadAsync_SourceKindNotResources_Throws() => UniTask.ToCoroutine(async () =>
        {
            var foreign = new ConfigSource((ConfigSourceKind)99, AssetName);

            await BaseTestAsync.CatchAsync<ArgumentException>(
                async () => await CreateReader().ReadAsync<ResourcesFixtureAsset>(foreign, CancellationToken.None));
        });

        protected override IConfigSourceReader CreateReader()
        {
            return new ResourcesConfigSource();
        }

        protected override void AssertIsTheExistingAsset(ResourcesFixtureAsset asset)
        {
            Assert.AreEqual(FixtureId, asset.Id);
        }
    }
}
