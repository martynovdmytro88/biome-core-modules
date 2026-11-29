using System.Linq;
using Biome.LocalStore;
using Biome.LocalStore.Abstract;
using Biome.LocalStore.Config;
using Biome.LocalStore.Fakes;
using Biome.PlayerData.Abstract;
using Biome.PlayerData.Data;
using NUnit.Framework;

namespace Biome.PlayerData.Editor.Tests.Base
{
    /// <summary>
    /// Binds the package's store-free contract suite to the base service over LocalStore, and keeps the store-backed
    /// cases beside it: the first-launch snapshot read on start, the one-shot write, the failed-read policy, the
    /// notifications port called on a change (and no bus anywhere), the default port's event and derivation.
    /// </summary>
    [TestFixture]
    public sealed class ProductionPlayerDataContractTests : PlayerDataContractTests
    {
        [Test]
        public void MarkLaunched_EmptyStore_NextServiceIsNotFirstLaunch()
        {
            ILocalStoreService store = MemoryStore();
            IPlayerDataService first = Create(store);
            Assert.IsTrue(first.IsFirstLaunch);

            first.MarkLaunched();

            Assert.IsFalse(Create(store).IsFirstLaunch);
        }

        [Test]
        public void IsFirstLaunch_CorruptRecord_IsTrue()
        {
            Assert.IsTrue(Create(new StatusStore(ReadStatus.Corrupt)).IsFirstLaunch);
        }

        [Test]
        public void IsFirstLaunch_VersionMismatchRecord_IsTrue()
        {
            Assert.IsTrue(Create(new StatusStore(ReadStatus.VersionMismatch)).IsFirstLaunch);
        }

        [Test]
        public void MarkLaunched_CalledTwice_WritesAndFlushesOnce()
        {
            var store = new StatusStore(ReadStatus.Missing);
            IPlayerDataService service = Create(store);

            service.MarkLaunched();
            service.MarkLaunched();

            Assert.AreEqual(1, store.SetCount);
            Assert.AreEqual(1, store.FlushCount);
        }

        [Test]
        public void MarkLaunched_EmptyStore_CallsThePortChangedOnce()
        {
            var port = new CountingNotifications();
            IPlayerDataService service = Create(MemoryStore(), port);

            service.MarkLaunched();

            Assert.AreEqual(1, port.ChangedCount);
        }

        [Test]
        public void MarkLaunched_CalledTwice_CallsThePortChangedOnce()
        {
            var port = new CountingNotifications();
            IPlayerDataService service = Create(MemoryStore(), port);

            service.MarkLaunched();
            service.MarkLaunched();

            Assert.AreEqual(1, port.ChangedCount);
        }

        [Test]
        public void MarkLaunched_AlreadyLaunchedStore_CallsThePortNever()
        {
            ILocalStoreService store = MemoryStore();
            Create(store).MarkLaunched();
            var port = new CountingNotifications();
            IPlayerDataService service = Create(store, port);

            service.MarkLaunched();

            Assert.AreEqual(0, port.ChangedCount);
        }

        [Test]
        public void MarkLaunched_CorruptRecord_CallsThePortChangedOnce()
        {
            var port = new CountingNotifications();
            IPlayerDataService service = Create(new StatusStore(ReadStatus.Corrupt), port);

            service.MarkLaunched();

            Assert.AreEqual(1, port.ChangedCount);
        }

        [Test]
        public void MarkLaunched_DefaultPort_RaisesPlayerDataChangedOnce()
        {
            var port = new PlayerDataNotifications();
            var raised = 0;
            port.PlayerDataChanged += () => raised++;
            IPlayerDataService service = Create(MemoryStore(), port);

            service.MarkLaunched();
            service.MarkLaunched();

            Assert.AreEqual(1, raised);
        }

        [Test]
        public void Runtime_ReferencesNoBus()
        {
            string[] buses = typeof(PlayerDataService).Assembly.GetReferencedAssemblies()
                .Select(a => a.Name)
                .Where(n => n.StartsWith("Biome.EventBus"))
                .ToArray();

            Assert.That(buses, Is.Empty);
            Assert.That(typeof(PlayerDataService).GetConstructors().Single().GetParameters().Select(p => p.ParameterType),
                Is.EquivalentTo(new[] { typeof(ILocalStoreService), typeof(IPlayerDataNotifications) }));
        }

        [Test]
        public void DerivedService_OverridesMarkLaunched_KeepsTheBaseWrite()
        {
            ILocalStoreService store = MemoryStore();
            var derived = new CountingService(store, new CountingNotifications());

            derived.MarkLaunched();

            Assert.AreEqual(1, derived.MarkCount);
            Assert.IsFalse(Create(store).IsFirstLaunch);
        }

        [Test]
        public void Entry_PlayerDataRecord_ResolvesToOneKeyAtVersionOne()
        {
            bool resolved = Registry().TryResolve(typeof(PlayerDataRecord), out LocalStoreEntry entry);

            Assert.IsTrue(resolved);
            Assert.AreEqual(PlayerDataStoreEntry.Entry, entry);
            Assert.AreEqual(1, entry.Version);
            Assert.IsNotEmpty(entry.Key);
        }

        protected override IPlayerDataService CreateFresh()
        {
            return Create(MemoryStore());
        }

        private static IPlayerDataService Create(ILocalStoreService store)
        {
            return Create(store, new CountingNotifications());
        }

        private static IPlayerDataService Create(ILocalStoreService store, IPlayerDataNotifications notifications)
        {
            return new PlayerDataService(store, notifications);
        }

        private static ILocalStoreService MemoryStore()
        {
            return LocalStoreFactory.Create(new InMemoryLocalStoreBackend(), Registry(), LocalStoreLimits.Placeholder);
        }

        private static ILocalStoreRegistry Registry()
        {
            return new DictionaryLocalStoreRegistry()
                .Add<PlayerDataRecord>(PlayerDataStoreEntry.Key, PlayerDataStoreEntry.Version);
        }

        /// <summary>A port double that counts its calls.</summary>
        private sealed class CountingNotifications : IPlayerDataNotifications
        {
            public int ChangedCount { get; private set; }

            public void Changed()
            {
                ChangedCount++;
            }
        }

        /// <summary>A project's derived service: counts the calls and keeps the base behaviour.</summary>
        private sealed class CountingService : PlayerDataService
        {
            public CountingService(ILocalStoreService store, IPlayerDataNotifications notifications)
                : base(store, notifications)
            {
            }

            public int MarkCount { get; private set; }

            public override void MarkLaunched()
            {
                MarkCount++;
                base.MarkLaunched();
            }
        }

        /// <summary>
        /// A test-local store double for the read failures the shipped fake cannot seed: every read returns the given
        /// status, and the writes are counted.
        /// </summary>
        private sealed class StatusStore : ILocalStoreService
        {
            private readonly ReadStatus _status;

            public StatusStore(ReadStatus status)
            {
                _status = status;
            }

            public int SetCount { get; private set; }

            public int FlushCount { get; private set; }

            public bool TryGet<T>(out T value, out ReadStatus status)
            {
                value = default;
                status = _status;
                return false;
            }

            public void Set<T>(T value)
            {
                SetCount++;
            }

            public bool Has<T>()
            {
                return false;
            }

            public void Remove<T>()
            {
            }

            public void Clear()
            {
            }

            public void Flush()
            {
                FlushCount++;
            }
        }
    }
}
