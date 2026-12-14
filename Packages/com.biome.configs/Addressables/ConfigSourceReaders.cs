using System.Collections.Generic;
using Biome.Configs.Abstract;

namespace Biome.Configs.Addressables
{
    /// <summary>The default creation point of the reader over every <see cref="ConfigSourceKind"/> the package reads.</summary>
    public static class ConfigSourceReaders
    {
        /// <summary>
        /// Creates a <see cref="ConfigSourceReader"/> with a <see cref="ResourcesConfigSource"/> and an
        /// <see cref="AddressablesConfigSource"/>. The caller disposes it.
        /// </summary>
        public static ConfigSourceReader Create()
        {
            return new ConfigSourceReader(new Dictionary<ConfigSourceKind, IConfigSourceReader>
            {
                { ConfigSourceKind.Resources, new ResourcesConfigSource() },
                { ConfigSourceKind.Addressables, new AddressablesConfigSource() },
            });
        }
    }
}
