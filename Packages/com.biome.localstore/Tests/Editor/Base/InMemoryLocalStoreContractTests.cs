using Biome.LocalStore.Abstract;
using Biome.LocalStore.Config;
using Biome.LocalStore.Editor.Tests;
using Biome.LocalStore.Fakes;
using NUnit.Framework;

namespace Biome.LocalStore.Editor.Tests.Base
{
    /// <summary>
    /// Binds the package's service contract to the base store over the in-memory backend, and proves derivation: a
    /// derived store overrides a member and the base still keeps the record.
    /// </summary>
    [TestFixture]
    public sealed class InMemoryLocalStoreContractTests : LocalStoreContractTests
    {
        protected override ILocalStoreBackend CreateBackend() => new InMemoryLocalStoreBackend();

        protected override ILocalStoreService CreateStore(ILocalStoreBackend backend, ILocalStoreRegistry registry, LocalStoreLimits limits)
        {
            return new LocalStore(backend, registry, limits);
        }

        [Test]
        public void DerivedStore_OverridesSet_AndTheBaseStillStores()
        {
            var registry = new DictionaryLocalStoreRegistry().Add<int>("derived", 1);
            var store = new CountingStore(new InMemoryLocalStoreBackend(), registry);

            store.Set(7);

            Assert.That(store.Writes, Is.EqualTo(1));
            Assert.That(store.TryGet(out int value, out ReadStatus status), Is.True);
            Assert.That(status, Is.EqualTo(ReadStatus.Ok));
            Assert.That(value, Is.EqualTo(7));
        }

        private sealed class CountingStore : LocalStore
        {
            public int Writes;

            public CountingStore(ILocalStoreBackend backend, ILocalStoreRegistry registry)
                : base(backend, registry, LocalStoreLimits.Placeholder) { }

            public override void Set<T>(T value)
            {
                Writes++;
                base.Set(value);
            }
        }
    }
}
