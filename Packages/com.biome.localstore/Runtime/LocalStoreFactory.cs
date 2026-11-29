using System;
using Biome.LocalStore.Abstract;
using Biome.LocalStore.Config;

namespace Biome.LocalStore
{
    /// <summary>The default creation point of the store: builds the base <see cref="LocalStore"/> over a backend.</summary>
    public static class LocalStoreFactory
    {
        /// <summary>The store over <c>UnityEngine.PlayerPrefs</c>; reads its manifest from the backend on first use.</summary>
        public static ILocalStoreService CreatePlayerPrefs(ILocalStoreRegistry registry, LocalStoreLimits limits)
        {
            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            return new LocalStore(new PlayerPrefsLocalStoreBackend(), registry, limits);
        }

        /// <summary>The store over the given backend (an in-memory fake, a project's own backend).</summary>
        public static ILocalStoreService Create(ILocalStoreBackend backend, ILocalStoreRegistry registry, LocalStoreLimits limits)
        {
            if (backend == null)
            {
                throw new ArgumentNullException(nameof(backend));
            }

            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            return new LocalStore(backend, registry, limits);
        }
    }
}
