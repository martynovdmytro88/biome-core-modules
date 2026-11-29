using System;
using Biome.EventBus.Abstract;
using Biome.GameStates.Abstract;
using Biome.GameStates.Data;
using Biome.GameStates.Events;

namespace Biome.GameStates.Installers
{
    /// <summary>
    /// The host bridge of the GameStates notifications port: publishes <see cref="StateSwitchedEvent"/> and
    /// <see cref="StateErrorEvent"/> on the app's bus, so the app behaves as when the machine published them itself.
    /// </summary>
    public sealed class EventBusStateNotifications : IStateNotifications
    {
        private readonly IEventPublisher _events;

        /// <exception cref="ArgumentNullException"><paramref name="events"/> is null.</exception>
        public EventBusStateNotifications(IEventPublisher events)
        {
            _events = events ?? throw new ArgumentNullException(nameof(events));
        }

        /// <inheritdoc />
        public void StateSwitched(Type from, Type to, StateLevel level)
        {
            _events.Publish(new StateSwitchedEvent(from, to, level));
        }

        /// <inheritdoc />
        public void StateFailed(Type state, StateLevel level, StatePhase phase, Exception exception)
        {
            _events.Publish(new StateErrorEvent(state, level, phase, exception));
        }
    }
}
