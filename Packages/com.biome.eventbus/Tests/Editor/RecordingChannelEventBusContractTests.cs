using Biome.EventBus.Abstract;
using Biome.EventBus.Fakes;
using NUnit.Framework;

namespace Biome.EventBus.Editor.Tests
{
    /// <summary>Binds the contract to the recording fake of a channel (fail-fast, so both hooks build the same bus).</summary>
    [TestFixture]
    public sealed class RecordingChannelEventBusContractTests : EventBusContractTests
    {
        protected override IEventBus CreateBus() => new RecordingEventBus<TestChannelA>();

        protected override IEventBus CreateRethrowBus() => new RecordingEventBus<TestChannelA>();
    }
}
