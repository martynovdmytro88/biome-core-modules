using System;
using Biome.EventBus.Abstract;
using Biome.PlayerData.Abstract;
using Biome.PlayerData.Events;

namespace Biome.PlayerData.Installers
{
    /// <summary>
    /// The host bridge of the PlayerData notifications port: publishes <see cref="PlayerDataChangedEvent"/> on the app's
    /// bus, so the app behaves as when the service published it itself.
    /// </summary>
    public sealed class EventBusPlayerDataNotifications : IPlayerDataNotifications
    {
        private readonly IEventPublisher _events;

        /// <exception cref="ArgumentNullException"><paramref name="events"/> is null.</exception>
        public EventBusPlayerDataNotifications(IEventPublisher events)
        {
            _events = events ?? throw new ArgumentNullException(nameof(events));
        }

        /// <inheritdoc />
        public void Changed()
        {
            _events.Publish(new PlayerDataChangedEvent());
        }
    }
}
