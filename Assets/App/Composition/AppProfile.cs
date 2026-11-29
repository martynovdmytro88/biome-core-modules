using System;
using UnityEngine;

namespace Biome.App
{
    /// <summary>
    /// A composition profile as data: the file the composition root loads by its name. It holds only the reference to the
    /// scope prefab (a component implementing <see cref="IAppScope"/>, on the host's container) that runs the profile's
    /// composition; the environment and the state flow sit on that scope.
    /// It decides nothing at run time. Main thread only.
    /// </summary>
    [CreateAssetMenu(menuName = "Biome/App Profile")]
    public sealed class AppProfile : ScriptableObject
    {
        [SerializeField, Tooltip("The scope prefab's component that implements IAppScope.")]
        private MonoBehaviour _scope;

        /// <summary>The scope prefab that runs this profile's composition; null when it is missing or not an <see cref="IAppScope"/>.</summary>
        public IAppScope Scope => _scope as IAppScope;

        /// <summary>
        /// Checks the profile is complete. Throws <see cref="InvalidOperationException"/> when the scope is missing or does
        /// not implement <see cref="IAppScope"/>.
        /// </summary>
        public void Validate()
        {
            if (_scope == null)
            {
                throw new InvalidOperationException($"AppProfile '{name}' has no scope prefab.");
            }

            if (!(_scope is IAppScope))
            {
                throw new InvalidOperationException($"AppProfile '{name}': the scope '{_scope.GetType().Name}' does not implement IAppScope.");
            }
        }
    }
}
