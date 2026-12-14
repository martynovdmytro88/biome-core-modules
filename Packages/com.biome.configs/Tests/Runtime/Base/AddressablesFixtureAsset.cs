using UnityEngine;

namespace Biome.Configs.Tests.Base
{
    /// <summary>The asset the prebuild step makes addressable for the Addressables reader fixture.</summary>
    public sealed class AddressablesFixtureAsset : ScriptableObject
    {
        /// <summary>The address the prebuild step gives the asset.</summary>
        public const string Address = "configs-tests/fixture";

        /// <summary>The id the prebuild step writes, checked after the read.</summary>
        public const string FixtureId = "addressables-fixture";

        /// <summary>The type name of the prebuild and cleanup step.</summary>
        public const string PrebuildStep = "Biome.Configs.Tests.Base.Editor.AddressablesConfigTestContent";

        [SerializeField] private string _id;

        /// <summary>The id stored in the asset.</summary>
        public string Id
        {
            get => _id;
            set => _id = value;
        }
    }
}
