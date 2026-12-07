namespace Biome.EventBus.Abstract
{
    /// <summary>
    /// The bus of channel <typeparamref name="TChannel"/>: an <see cref="IEventBus"/> told apart by its type, so a
    /// consumer asks for it separately from the default bus and from other channels. The behaviour, lifetime and
    /// exceptions are those of <see cref="IEventBus"/>. The separation is between instances: an event published on one
    /// bus never reaches the listeners of another.
    /// </summary>
    /// <typeparam name="TChannel">The host's marker type that names the channel; the bus never creates or reads it.</typeparam>
    public interface IEventBus<TChannel> : IEventBus, IEventPublisher<TChannel>, IEventSubscriber<TChannel>
    {
    }
}
