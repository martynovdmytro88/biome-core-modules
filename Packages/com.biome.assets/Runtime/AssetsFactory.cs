using System;
using Biome.Assets.Abstract;

namespace Biome.Assets
{
    /// <summary>The default creation points of the Runtime layer: the base service over a backend.</summary>
    public static class AssetsFactory
    {
        /// <summary>One <see cref="IAssetsService"/> over Addressables; the returned instance is <see cref="System.IDisposable"/>.</summary>
        public static IAssetsService CreateAddressables() => Create(new AddressablesBackend());

        /// <summary>
        /// One <see cref="IAssetsService"/> — the base store and contexts — over <paramref name="backend"/> (a fake, a
        /// decorator, a project's own backend); the returned instance is <see cref="System.IDisposable"/>.
        /// </summary>
        public static IAssetsService Create(IAssetBackend backend)
        {
            if (backend == null)
            {
                throw new ArgumentNullException(nameof(backend));
            }

            return new AssetsService(backend);
        }
    }
}
