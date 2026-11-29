using System;
using UnityEditor;
using UnityEngine;

namespace Biome.GameStates.Editor
{
    /// <summary>
    /// The editor window of the state generator: state id, namespace and parent folder; the state is laid at
    /// <c>&lt;folder&gt;/&lt;StateId&gt;/</c>. The last namespace and folder are remembered per machine (EditorPrefs).
    /// </summary>
    internal sealed class GameStateGeneratorWindow : EditorWindow
    {
        internal const string NamespaceKey = "Biome.GameStates.Editor.CreateState.Namespace";
        internal const string FolderKey = "Biome.GameStates.Editor.CreateState.Folder";

        private string _stateId = string.Empty;
        private string _namespace = string.Empty;
        private string _folder = "Assets";

        [MenuItem("Biome/GameStates/Create State…", priority = 10)]
        private static void Open()
        {
            var window = GetWindow<GameStateGeneratorWindow>(true, "Create game state");
            window.minSize = new Vector2(420f, 110f);
            window._namespace = EditorPrefs.GetString(NamespaceKey, string.Empty);
            window._folder = EditorPrefs.GetString(FolderKey, "Assets");
            window.Show();
        }

        private void OnGUI()
        {
            _stateId = EditorGUILayout.TextField("State id", _stateId);
            _namespace = EditorGUILayout.TextField("Namespace", _namespace);
            _folder = EditorGUILayout.TextField("Folder", _folder);
            var valid = GameStateGenerator.IsValidStateId(_stateId) && !string.IsNullOrWhiteSpace(_namespace) && !string.IsNullOrWhiteSpace(_folder);
            using (new EditorGUI.DisabledScope(!valid))
            {
                if (GUILayout.Button("Create"))
                {
                    Create();
                }
            }
        }

        private void Create()
        {
            var folder = _folder.TrimEnd('/') + "/" + _stateId;
            try
            {
                var created = GameStateGenerator.Generate(_stateId, _namespace.Trim(), folder);
                EditorPrefs.SetString(NamespaceKey, _namespace.Trim());
                EditorPrefs.SetString(FolderKey, _folder.TrimEnd('/'));
                AssetDatabase.Refresh();
                Debug.Log($"[GameStates] state '{_stateId}' laid at {folder} ({created.Count} files)");
                Close();
            }
            catch (Exception exception) when (exception is ArgumentException || exception is InvalidOperationException)
            {
                EditorUtility.DisplayDialog("Create game state", exception.Message, "OK");
            }
        }
    }
}
