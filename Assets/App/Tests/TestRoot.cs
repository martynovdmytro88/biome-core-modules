using VContainer.Unity;

namespace Biome.App.Tests
{
    /// <summary>The live root as the VContainer variant's scope: the tests reach its container and its child scopes.</summary>
    internal static class TestRoot
    {
        /// <summary><see cref="AppCompositionRoot.Active"/> as a <see cref="LifetimeScope"/>; null when no root is up.</summary>
        internal static LifetimeScope Active => AppCompositionRoot.Active as LifetimeScope;
    }
}
