using System;
using System.Collections;
using System.Threading;
using Biome.Configs.Abstract;
using Biome.Configs.Addressables;
using Biome.Configs.Tests.Base;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Biome.Configs.Editor.Tests.Base
{
    /// <summary>
    /// The production <see cref="AddressablesConfigSource"/> outside Play Mode, over the asset the PlayMode prebuild
    /// step makes addressable: Addressables completes its operations only on a player-loop update, which Edit Mode
    /// runs only on request.
    /// </summary>
    [TestFixture]
    [PrebuildSetup(AddressablesFixtureAsset.PrebuildStep)]
    [PostBuildCleanup(AddressablesFixtureAsset.PrebuildStep)]
    public sealed class AddressablesConfigSourceEditModeTests
    {
        private const int ReadTimeoutMilliseconds = 30000;

        private static ConfigSource ExistingSource =>
            new ConfigSource(ConfigSourceKind.Addressables, AddressablesFixtureAsset.Address);

        [UnityTest]
        [Timeout(ReadTimeoutMilliseconds)]
        public IEnumerator ReadAsync_InEditMode_ReadsTheAsset() => UniTask.ToCoroutine(async () =>
        {
            using (var reader = new AddressablesConfigSource())
            {
                AddressablesFixtureAsset asset =
                    await reader.ReadAsync<AddressablesFixtureAsset>(ExistingSource, CancellationToken.None);

                Assert.AreEqual(AddressablesFixtureAsset.FixtureId, asset.Id);
            }
        });

        [UnityTest]
        [Timeout(ReadTimeoutMilliseconds)]
        public IEnumerator ReadAsync_InEditModeTokenCancelled_Throws() => UniTask.ToCoroutine(async () =>
        {
            using (var reader = new AddressablesConfigSource())
            using (var cancellation = new CancellationTokenSource())
            {
                UniTask<AddressablesFixtureAsset> read =
                    reader.ReadAsync<AddressablesFixtureAsset>(ExistingSource, cancellation.Token);
                cancellation.Cancel();

                await BaseTestAsync.CatchAsync<OperationCanceledException>(async () => await read);
            }
        });
    }
}
