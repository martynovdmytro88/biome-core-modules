using System;
using System.Collections.Generic;
using Biome.Configs.Abstract;
using Biome.Configs.Data;

namespace Biome.Configs
{
    /// <summary>
    /// The default creation point of the service: builds the base <see cref="ConfigsService"/> over a fresh
    /// <see cref="ConfigStore"/>, the given source reader and loaders.
    /// </summary>
    public static class ConfigsFactory
    {
        /// <summary>
        /// The service over <paramref name="sourceReader"/> and every registered <paramref name="loaders"/>, with no base
        /// configs. Throws <see cref="ArgumentNullException"/> for a null argument or a null loader.
        /// </summary>
        public static ConfigsService Create(IConfigSourceReader sourceReader, IReadOnlyList<IConfigLoader> loaders)
        {
            return Create(sourceReader, loaders, Array.Empty<object>());
        }

        /// <summary>
        /// The service over <paramref name="sourceReader"/>, <paramref name="loaders"/> and the configs landed at the init
        /// (<paramref name="baseConfigs"/>). Throws <see cref="ArgumentNullException"/> for a null argument or element.
        /// </summary>
        public static ConfigsService Create(
            IConfigSourceReader sourceReader,
            IReadOnlyList<IConfigLoader> loaders,
            IReadOnlyList<object> baseConfigs)
        {
            return new ConfigsService(new ConfigStore(), sourceReader, loaders, baseConfigs);
        }
    }
}
