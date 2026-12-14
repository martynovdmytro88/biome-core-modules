using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Biome.Configs.Abstract;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Biome.Configs.Editor.Tests
{
    /// <summary>The kind dispatcher over in-memory readers: the route, the unknown kind, the ownership.</summary>
    [TestFixture]
    public sealed class ConfigSourceReaderDispatchTests
    {
        [UnityTest]
        public IEnumerator ReadAsync_EachKind_ReadsThroughItsReader() => UniTask.ToCoroutine(async () =>
        {
            var resources = new NamedReader("resources");
            var addressables = new NamedReader("addressables");
            using (ConfigSourceReader reader = CreateReader(resources, addressables))
            {
                string first = await reader.ReadAsync<string>(
                    new ConfigSource(ConfigSourceKind.Resources, "a"), CancellationToken.None);
                string second = await reader.ReadAsync<string>(
                    new ConfigSource(ConfigSourceKind.Addressables, "b"), CancellationToken.None);

                Assert.AreEqual("resources:a", first);
                Assert.AreEqual("addressables:b", second);
            }
        });

        [UnityTest]
        public IEnumerator ReadAsync_KindWithoutReader_ThrowsNamingTheKind() => UniTask.ToCoroutine(async () =>
        {
            using (ConfigSourceReader reader = CreateReader(new NamedReader("resources"), new NamedReader("addressables")))
            {
                ArgumentException exception = await ConfigsTestAsync.CatchAsync<ArgumentException>(
                    async () => await reader.ReadAsync<string>(
                        new ConfigSource((ConfigSourceKind)99, "a"), CancellationToken.None));

                StringAssert.Contains("99", exception.Message);
            }
        });

        [Test]
        public void Dispose_Twice_DisposesEachOwnedReaderOnce()
        {
            var resources = new NamedReader("resources");
            var addressables = new NamedReader("addressables");
            ConfigSourceReader reader = CreateReader(resources, addressables);

            reader.Dispose();
            reader.Dispose();

            Assert.AreEqual(1, resources.DisposeCount);
            Assert.AreEqual(1, addressables.DisposeCount);
        }

        private static ConfigSourceReader CreateReader(IConfigSourceReader resources, IConfigSourceReader addressables)
        {
            return new ConfigSourceReader(new Dictionary<ConfigSourceKind, IConfigSourceReader>
            {
                { ConfigSourceKind.Resources, resources },
                { ConfigSourceKind.Addressables, addressables },
            });
        }

        private sealed class NamedReader : IConfigSourceReader, IDisposable
        {
            private readonly string _name;

            public NamedReader(string name)
            {
                _name = name;
            }

            public int DisposeCount { get; private set; }

            public UniTask<T> ReadAsync<T>(ConfigSource source, CancellationToken ct) where T : class
            {
                return UniTask.FromResult((T)(object)$"{_name}:{source.Path}");
            }

            public void Dispose()
            {
                DisposeCount++;
            }
        }
    }
}
