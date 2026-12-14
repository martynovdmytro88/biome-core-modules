using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using UnityEngine.TestTools;

namespace Biome.Configs.Tests.Base.Editor
{
    /// <summary>
    /// The PlayMode prebuild and cleanup of the Addressables reader fixture. The prebuild creates the fixture asset,
    /// puts it in a temporary group at <see cref="AddressablesFixtureAsset.Address"/> and selects the Use Asset
    /// Database play mode. The cleanup removes the group and the asset and restores the play mode; settings the
    /// prebuild had to create are deleted again.
    /// </summary>
    public sealed class AddressablesConfigTestContent : IPrebuildSetup, IPostBuildCleanup
    {
        private const string GroupName = "Biome Configs Tests";
        private const string FixtureFolderName = "ConfigsAddressablesFixture";
        private const string FixtureFolder = "Assets/" + FixtureFolderName;
        private const string FixturePath = FixtureFolder + "/AddressablesFixtureAsset.asset";
        private const int UseAssetDatabaseIndex = 0;
        private const string PlayModeIndexKey = "Biome.Configs.Tests.Base.Editor.PlayModeIndex";
        private const string CreatedSettingsKey = "Biome.Configs.Tests.Base.Editor.CreatedSettings";

        /// <inheritdoc />
        public void Setup()
        {
            bool settingsExisted = AddressableAssetSettingsDefaultObject.SettingsExists;
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            AddressableAssetGroup group = settings.FindGroup(GroupName);
            if (group == null)
            {
                // The state to restore is taken only by the call that creates the group, so a repeated prebuild keeps it.
                SessionState.SetInt(PlayModeIndexKey, settings.ActivePlayModeDataBuilderIndex);
                SessionState.SetBool(CreatedSettingsKey, !settingsExisted);
                // No schema: Use Asset Database mode reads the entries as they are.
                group = settings.CreateGroup(GroupName, false, false, false, null);
            }

            CreateFixtureAsset();
            AddressableAssetEntry entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(FixturePath), group);
            entry.address = AddressablesFixtureAsset.Address;
            settings.ActivePlayModeDataBuilderIndex = UseAssetDatabaseIndex;
            AssetDatabase.SaveAssets();
        }

        /// <inheritdoc />
        public void Cleanup()
        {
            AssetDatabase.DeleteAsset(FixtureFolder);
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                return;
            }

            AddressableAssetGroup group = settings.FindGroup(GroupName);
            if (group != null)
            {
                settings.RemoveGroup(group);
            }

            settings.ActivePlayModeDataBuilderIndex = SessionState.GetInt(PlayModeIndexKey, settings.ActivePlayModeDataBuilderIndex);
            if (SessionState.GetBool(CreatedSettingsKey, false))
            {
                string folder = settings.ConfigFolder;
                EditorBuildSettings.RemoveConfigObject(AddressableAssetSettingsDefaultObject.kDefaultConfigObjectName);
                AssetDatabase.DeleteAsset(folder);
            }

            AssetDatabase.SaveAssets();
            SessionState.EraseInt(PlayModeIndexKey);
            SessionState.EraseBool(CreatedSettingsKey);
        }

        private static void CreateFixtureAsset()
        {
            if (!AssetDatabase.IsValidFolder(FixtureFolder))
            {
                AssetDatabase.CreateFolder("Assets", FixtureFolderName);
            }

            AssetDatabase.DeleteAsset(FixturePath);
            AddressablesFixtureAsset asset = ScriptableObject.CreateInstance<AddressablesFixtureAsset>();
            asset.Id = AddressablesFixtureAsset.FixtureId;
            AssetDatabase.CreateAsset(asset, FixturePath);
        }
    }
}
