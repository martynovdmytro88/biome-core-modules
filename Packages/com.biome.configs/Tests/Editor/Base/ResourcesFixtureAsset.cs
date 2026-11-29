using UnityEngine;

namespace Biome.Configs.Editor.Tests.Base
{
    /// <summary>
    /// The asset the Resources reader fixture puts under a Resources folder. A ScriptableObject: the file name equals
    /// the class name, so Unity can bind the saved asset to its script.
    /// </summary>
    public sealed class ResourcesFixtureAsset : ScriptableObject
    {
        /// <summary>The id the fixture writes, checked after the read.</summary>
        public string Id;
    }
}
