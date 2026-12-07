using Biome.EventBus.Abstract;
using Biome.EventBus.Config;

namespace Biome.EventBus
{
    /// <summary>
    /// The base bus of channel <typeparamref name="TChannel"/>: <see cref="EventBus"/> with the channel in its type.
    /// Derive from it as from <see cref="EventBus"/>.
    /// </summary>
    public class EventBus<TChannel> : EventBus, IEventBus<TChannel>
    {
        public EventBus(EventBusConfig config, IEventErrorSink errorSink = null, IEventTrace trace = null)
            : base(config, errorSink, trace)
        {
        }
    }
}
