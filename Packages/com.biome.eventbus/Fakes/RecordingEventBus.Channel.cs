using Biome.EventBus.Abstract;

namespace Biome.EventBus.Fakes
{
    /// <summary>The recording fake of <see cref="IEventBus{TChannel}"/>; behaves as <see cref="RecordingEventBus"/>.</summary>
    public class RecordingEventBus<TChannel> : RecordingEventBus, IEventBus<TChannel>
    {
    }
}
