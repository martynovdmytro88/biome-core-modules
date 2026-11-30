using System.Collections.Generic;
using Biome.App.Generated;
using Biome.GameStates.Abstract;

namespace Biome.App.Tests
{
    /// <summary>
    /// The test variant of the profile scope: the plugged modules over the test environment and the test flow, whose Init
    /// state scope holds the fakes.
    /// </summary>
    public sealed class TestScope : AppProfileScope
    {
        protected override void DeclareStates(ICollection<AppStateCatalog.Entry> states)
        {
            var services = new List<StateService> { StateService.Type<IStateScenarioHandler, DefaultStateScenarioHandler>() };
            services.AddRange(TestInitStateInstaller.Fakes());
            states.Add(AppStateCatalog.Entry.Of<TestInitState, TestInitStateInstaller>(services.ToArray()));
        }
    }
}
