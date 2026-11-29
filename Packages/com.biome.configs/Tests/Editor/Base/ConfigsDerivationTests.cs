using System;
using System.Collections;
using System.Threading;
using Biome.Configs.Abstract;
using Biome.Configs.Data;
using Biome.Configs.Fakes;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Biome.Configs.Editor.Tests.Base
{
    /// <summary>The factory's default service and a project's derived service and provider over the base.</summary>
    [TestFixture]
    public sealed class ConfigsDerivationTests
    {
        [UnityTest]
        public IEnumerator Factory_Create_InitializesWithNoBaseConfigs() => UniTask.ToCoroutine(async () =>
        {
            ConfigsService service = ConfigsFactory.Create(new ResourcesConfigSource(), Array.Empty<IConfigLoader>());

            await service.InitializeAsync(new FakeConfigsEnvironment("test"), CancellationToken.None);

            Assert.IsTrue(service.IsInitialized);
            Assert.IsFalse(service.TryGet<TestConfigA>(out _));
        });

        [UnityTest]
        public IEnumerator DerivedService_OverridesTryGet_TheProviderReadsTheOverride() => UniTask.ToCoroutine(async () =>
        {
            var fallback = new TestConfigA(7);
            var service = new FallbackConfigsService(fallback);
            await service.InitializeAsync(new FakeConfigsEnvironment("test"), CancellationToken.None);

            var provider = new TracingConfigProvider<TestConfigA>(service);

            Assert.AreSame(fallback, provider.Value);
            Assert.AreEqual(1, provider.Reads);
        });

        private sealed class FallbackConfigsService : ConfigsService
        {
            private readonly TestConfigA _fallback;

            public FallbackConfigsService(TestConfigA fallback)
                : base(new ConfigStore(), new ResourcesConfigSource(), Array.Empty<IConfigLoader>(), Array.Empty<object>())
            {
                _fallback = fallback;
            }

            public override bool TryGet<T>(out T config)
            {
                if (base.TryGet(out config))
                {
                    return true;
                }

                config = _fallback as T;
                return config != null;
            }
        }

        private sealed class TracingConfigProvider<T> : ConfigProvider<T> where T : class
        {
            public TracingConfigProvider(IConfigsReader reader)
                : base(reader)
            {
            }

            public int Reads { get; private set; }

            public override T Value
            {
                get
                {
                    Reads++;
                    return base.Value;
                }
            }
        }
    }
}
