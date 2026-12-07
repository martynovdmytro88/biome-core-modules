using Biome.EventBus.Abstract;
using Biome.EventBus.Config;
using Biome.EventBus.Data;
using Biome.EventBus.Editor.Tests;
using NUnit.Framework;

namespace Biome.EventBus.Editor.Tests.Base
{
    /// <summary>Binds the package's contract suite to the base bus of a channel, as the factory builds it.</summary>
    [TestFixture]
    public sealed class ProductionChannelEventBusContractTests : EventBusContractTests
    {
        protected override IEventBus CreateBus() => EventBusFactory.Create<TestChannelA>();

        protected override IEventBus CreateRethrowBus() => EventBusFactory.Create<TestChannelA>(new EventBusConfig { ExceptionPolicy = ExceptionPolicy.Rethrow });
    }
}
