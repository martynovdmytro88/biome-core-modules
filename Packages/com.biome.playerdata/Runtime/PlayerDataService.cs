using System;
using Biome.LocalStore.Abstract;
using Biome.PlayerData.Abstract;
using Biome.PlayerData.Data;

namespace Biome.PlayerData
{
    /// <summary>
    /// The base <see cref="IPlayerDataService"/> over LocalStore. Reads the record once at construction; a missing,
    /// corrupt or version-mismatched record reads as a first launch. Reports through
    /// <see cref="IPlayerDataNotifications.Changed"/> after the record actually changes. Derive and override
    /// <see cref="MarkLaunched"/> or <see cref="IsFirstLaunch"/>; a derived service sees <see cref="Store"/>,
    /// <see cref="Notifications"/> and <see cref="HasLaunched"/>. Main thread only.
    /// </summary>
    public class PlayerDataService : IPlayerDataService
    {
        private readonly bool _isFirstLaunch;

        /// <exception cref="ArgumentNullException"><paramref name="store"/> or <paramref name="notifications"/> is null.</exception>
        public PlayerDataService(ILocalStoreService store, IPlayerDataNotifications notifications)
        {
            Store = store ?? throw new ArgumentNullException(nameof(store));
            Notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));

            HasLaunched = Store.TryGet(out PlayerDataRecord record, out _) && record.HasLaunched;
            _isFirstLaunch = !HasLaunched;
        }

        /// <inheritdoc />
        public virtual bool IsFirstLaunch => _isFirstLaunch;

        /// <summary>The store the record is read from and written to.</summary>
        protected ILocalStoreService Store { get; }

        /// <summary>The port the service reports changes through.</summary>
        protected IPlayerDataNotifications Notifications { get; }

        /// <summary>Whether the stored record says the player has launched, as of now (not the session snapshot).</summary>
        protected bool HasLaunched { get; private set; }

        /// <inheritdoc />
        public virtual void MarkLaunched()
        {
            if (HasLaunched)
            {
                return;
            }

            Store.Set(new PlayerDataRecord { HasLaunched = true });
            Store.Flush();
            HasLaunched = true;
            Notifications.Changed();
        }
    }
}
