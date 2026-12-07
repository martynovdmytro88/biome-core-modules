namespace Biome.EventBus.Abstract
{
    /// <summary>The producer's side of the bus of channel <typeparamref name="TChannel"/>.</summary>
    /// <typeparam name="TChannel">The host's marker type that names the channel; the bus never creates or reads it.</typeparam>
    public interface IEventPublisher<TChannel> : IEventPublisher
    {
    }
}
