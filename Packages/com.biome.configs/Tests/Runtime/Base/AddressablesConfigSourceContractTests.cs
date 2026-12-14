using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Biome.Configs.Abstract;
using Biome.Configs.Addressables;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.TestTools;
using UnityAddressables = UnityEngine.AddressableAssets.Addressables;

namespace Biome.Configs.Tests.Base
{
    /// <summary>
    /// Binds the package's source-reader contract to the production <see cref="AddressablesConfigSource"/>, in Use
    /// Asset Database mode, over the asset the prebuild step makes addressable, plus its own behaviour.
    /// </summary>
    [TestFixture]
    [PrebuildSetup(AddressablesFixtureAsset.PrebuildStep)]
    [PostBuildCleanup(AddressablesFixtureAsset.PrebuildStep)]
    public sealed class AddressablesConfigSourceContractTests : ConfigSourceReaderContractTests<AddressablesFixtureAsset>
    {
        private const string MissingAddress = "configs-tests/no-such-asset";

        private readonly List<IDisposable> _readers = new();

        protected override ConfigSource ExistingSource =>
            new ConfigSource(ConfigSourceKind.Addressables, AddressablesFixtureAsset.Address);

        protected override ConfigSource MissingSource =>
            new ConfigSource(ConfigSourceKind.Addressables, MissingAddress);

        [TearDown]
        public void DisposeReaders()
        {
            foreach (IDisposable reader in _readers)
            {
                reader.Dispose();
            }

            _readers.Clear();
        }

        [UnityTest]
        public IEnumerator ReadAsync_SourceKindNotAddressables_Throws() => UniTask.ToCoroutine(async () =>
        {
            var foreign = new ConfigSource(ConfigSourceKind.Resources, AddressablesFixtureAsset.Address);

            await CatchAsync<ArgumentException>(
                async () => await CreateReader().ReadAsync<AddressablesFixtureAsset>(foreign, CancellationToken.None));
        });

        [UnityTest]
        public IEnumerator ReadAsync_AssetOfAnotherType_Throws() => UniTask.ToCoroutine(async () =>
        {
            await CatchAsync<InvalidOperationException>(
                async () => await CreateReader().ReadAsync<Texture2D>(ExistingSource, CancellationToken.None));
        });

        [UnityTest]
        public IEnumerator ReadAsync_MissingSource_NamesTheKeyAndTheType() => UniTask.ToCoroutine(async () =>
        {
            InvalidOperationException exception = await CatchAsync<InvalidOperationException>(
                async () => await CreateReader().ReadAsync<AddressablesFixtureAsset>(MissingSource, CancellationToken.None));

            StringAssert.Contains(MissingAddress, exception.Message);
            StringAssert.Contains(nameof(AddressablesFixtureAsset), exception.Message);
        });

        [UnityTest]
        public IEnumerator Dispose_AfterRead_ReleasesTheHandle() => UniTask.ToCoroutine(async () =>
        {
            var reader = (AddressablesConfigSource)CreateReader();
            await reader.ReadAsync<AddressablesFixtureAsset>(ExistingSource, CancellationToken.None);
            // The same load shares the operation, so this copy stays valid only while somebody holds it. A completion
            // callback holds it too, so each load is followed by a frame.
            await UniTask.Yield();
            AsyncOperationHandle<UnityEngine.Object> probe =
                UnityAddressables.LoadAssetAsync<UnityEngine.Object>(AddressablesFixtureAsset.Address);
            await probe.ToUniTask();
            await UniTask.Yield();
            UnityAddressables.Release(probe);
            Assert.IsTrue(probe.IsValid(), "the reader keeps the handle");

            reader.Dispose();

            Assert.IsFalse(probe.IsValid());
        });

        [UnityTest]
        public IEnumerator ReadAsync_AfterDispose_Throws() => UniTask.ToCoroutine(async () =>
        {
            var reader = (AddressablesConfigSource)CreateReader();
            reader.Dispose();

            await CatchAsync<ObjectDisposedException>(
                async () => await reader.ReadAsync<AddressablesFixtureAsset>(ExistingSource, CancellationToken.None));
        });

        [UnityTest]
        public IEnumerator Create_AddressablesSource_ReadsTheAsset() => UniTask.ToCoroutine(async () =>
        {
            using (ConfigSourceReader reader = ConfigSourceReaders.Create())
            {
                AddressablesFixtureAsset asset =
                    await reader.ReadAsync<AddressablesFixtureAsset>(ExistingSource, CancellationToken.None);

                AssertIsTheExistingAsset(asset);
            }
        });

        protected override IConfigSourceReader CreateReader()
        {
            var reader = new AddressablesConfigSource();
            _readers.Add(reader);
            return reader;
        }

        protected override void AssertIsTheExistingAsset(AddressablesFixtureAsset asset)
        {
            Assert.AreEqual(AddressablesFixtureAsset.FixtureId, asset.Id);
        }

        private static async UniTask<TException> CatchAsync<TException>(Func<UniTask> action) where TException : Exception
        {
            try
            {
                await action();
            }
            catch (TException exception)
            {
                return exception;
            }

            Assert.Fail($"Expected {typeof(TException).Name}, but nothing was thrown.");
            return null;
        }
    }
}
