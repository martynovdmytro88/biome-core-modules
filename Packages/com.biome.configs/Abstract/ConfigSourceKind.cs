namespace Biome.Configs.Abstract
{
    /// <summary>The kind of place a config asset is read from.</summary>
    public enum ConfigSourceKind
    {
        /// <summary>A file under a <c>Resources/</c> folder; the path has no extension.</summary>
        Resources = 0,

        /// <summary>An addressable asset; the path is its address.</summary>
        Addressables = 1,
    }
}
