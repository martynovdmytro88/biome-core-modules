namespace Biome.App
{
    /// <summary>
    /// The App's scope as the App core sees it: a profile's composition on whatever container the host's <c>di</c>
    /// variant generates (VContainer, Zenject, none). The App core names no container type; it raises the scope, resolves
    /// the flow starter from it and shuts it down. Optional — the App's own convenience, never a requirement of the module
    /// integration contract. Main thread only.
    /// </summary>
    /// <remarks>
    /// The hooks run in this order: <see cref="OnLoad"/> once the scope holds its profile, before any registration;
    /// <see cref="OnInit"/> once the container is built; <see cref="OnInitComplete"/> once the flow entered its first state
    /// (the composition root calls it; a scope raised without the flow never reaches it). An implementation keeps them
    /// virtual and empty by default, so a profile variant overrides only what it needs.
    /// </remarks>
    public interface IAppScope
    {
        /// <summary>The profile this scope runs; null on the profile's prefab before it is raised.</summary>
        AppProfile Profile { get; }

        /// <summary>
        /// Called on the profile's scope prefab: raises the live root scope of <paramref name="profile"/> and returns it.
        /// </summary>
        IAppScope RaiseRoot(AppProfile profile);

        /// <summary>Resolves a service of the built scope.</summary>
        T Resolve<T>();

        /// <summary>Disposes the scope's container and destroys what it owns.</summary>
        void Shutdown();

        /// <summary>The scope holds its profile; nothing is registered yet.</summary>
        void OnLoad();

        /// <summary>The container is built.</summary>
        void OnInit();

        /// <summary>The flow entered its first state.</summary>
        void OnInitComplete();
    }
}
