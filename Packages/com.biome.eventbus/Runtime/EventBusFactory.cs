using Biome.EventBus.Abstract;
using Biome.EventBus.Config;

namespace Biome.EventBus
{
    /// <summary>
    /// The default creation point of the base bus <see cref="EventBus"/> (a derived bus is built with its own
    /// constructor). Pure — no container, no state; the caller owns the returned bus and disposes it (the container
    /// does so for a registered instance).
    /// </summary>
    public static class EventBusFactory
    {
        /// <summary>
        /// Creates a synchronous base bus.
        /// </summary>
        /// <param name="config">The bus settings; <c>null</c> takes the defaults of a new <see cref="EventBusConfig"/>.</param>
        /// <param name="errorSink">Receives listener exceptions; <c>null</c> logs them to the Unity console.</param>
        /// <param name="trace">Receives dispatch traces; used only when <see cref="EventBusConfig.TracingEnabled"/> is set.</param>
        /// <returns>A new bus bound to the calling thread.</returns>
        /// <exception cref="System.ArgumentOutOfRangeException"><see cref="EventBusConfig.MaxDispatchDepth"/> is below 1.</exception>
        public static IEventBus Create(EventBusConfig config = null, IEventErrorSink errorSink = null, IEventTrace trace = null)
        {
            return new EventBus(config ?? new EventBusConfig(), errorSink, trace);
        }

        /// <summary>
        /// Creates a synchronous base bus of channel <typeparamref name="TChannel"/>. Every call returns a new bus,
        /// independent of every other one, also of an earlier bus of the same channel. The parameters and exceptions are
        /// those of <see cref="Create"/>.
        /// </summary>
        public static IEventBus<TChannel> Create<TChannel>(EventBusConfig config = null, IEventErrorSink errorSink = null, IEventTrace trace = null)
        {
            return new EventBus<TChannel>(config ?? new EventBusConfig(), errorSink, trace);
        }
    }
}
