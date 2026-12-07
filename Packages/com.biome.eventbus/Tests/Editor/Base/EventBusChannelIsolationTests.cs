using Biome.EventBus.Abstract;
using Biome.EventBus.Editor.Tests;
using NUnit.Framework;

namespace Biome.EventBus.Editor.Tests.Base
{
    /// <summary>Proves that the buses the factory builds share no delivery, across channels and with the default bus.</summary>
    [TestFixture]
    public sealed class EventBusChannelIsolationTests
    {
        [Test]
        public void Publish_OnOneBus_ReachesNoOtherChannelNorTheDefaultBus()
        {
            using (IEventBus<TestChannelA> a = EventBusFactory.Create<TestChannelA>())
            using (IEventBus<TestChannelB> b = EventBusFactory.Create<TestChannelB>())
            using (IEventBus plain = EventBusFactory.Create())
            {
                var inA = 0;
                var inB = 0;
                var inPlain = 0;
                a.Subscribe((in TestDamageDealt _) => inA++);
                b.Subscribe((in TestDamageDealt _) => inB++);
                plain.Subscribe((in TestDamageDealt _) => inPlain++);

                a.Publish(new TestDamageDealt(1));
                Assert.That((inA, inB, inPlain), Is.EqualTo((1, 0, 0)));

                b.Publish(new TestDamageDealt(1));
                Assert.That((inA, inB, inPlain), Is.EqualTo((1, 1, 0)));

                plain.Publish(new TestDamageDealt(1));
                Assert.That((inA, inB, inPlain), Is.EqualTo((1, 1, 1)));
            }
        }

        [Test]
        public void Create_SameChannelTwice_ReturnsIndependentBuses()
        {
            using (IEventBus<TestChannelA> first = EventBusFactory.Create<TestChannelA>())
            using (IEventBus<TestChannelA> second = EventBusFactory.Create<TestChannelA>())
            {
                var inSecond = 0;
                second.Subscribe((in TestDamageDealt _) => inSecond++);

                first.Publish(new TestDamageDealt(1));

                Assert.That(first, Is.TypeOf<EventBus<TestChannelA>>());
                Assert.That(second, Is.Not.SameAs(first));
                Assert.That(inSecond, Is.EqualTo(0));
            }
        }
    }
}
