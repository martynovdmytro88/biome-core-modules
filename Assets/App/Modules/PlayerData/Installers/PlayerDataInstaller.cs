using Biome.PlayerData.Abstract;
using VContainer;
using VContainer.Unity;

namespace Biome.PlayerData.Installers
{
    /// <summary>
    /// One <see cref="IPlayerDataService"/> per scope, built by constructor injection over the scope's
    /// <c>ILocalStoreService</c>, reporting through <see cref="EventBusPlayerDataNotifications"/> (the bridge of the
    /// port to the scope's <c>IEventPublisher</c>). The store and the bus are registered by their own installers.
    /// </summary>
    public sealed class PlayerDataInstaller : IInstaller
    {
        public void Install(IContainerBuilder builder)
        {
            builder.Register<EventBusPlayerDataNotifications>(Lifetime.Singleton).As<IPlayerDataNotifications>();
            builder.Register<PlayerDataService>(Lifetime.Singleton).As<IPlayerDataService>();
        }
    }
}
