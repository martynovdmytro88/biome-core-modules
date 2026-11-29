using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Biome.App
{
    /// <summary>
    /// The app's composition root. Before the first scene loads, the bootstrap loads this asset from
    /// <c>Resources/</c>, selects a profile (an <see cref="AppProfile"/>) and raises its scope (an <see cref="IAppScope"/>)
    /// as the root: the scope's container is the host's <c>di</c> variant's business (the VContainer variant: one instance
    /// in DontDestroyOnLoad, the parent of every scene scope, disposed when it is destroyed). Selection only: it names no
    /// container type, no module type and no environment — the profile carries them.
    /// </summary>
    [CreateAssetMenu(menuName = "Biome/App Composition Root", fileName = ResourcePath)]
    public sealed class AppCompositionRoot : ScriptableObject
    {
        public const string ResourcePath = "AppCompositionRoot";

        /// <summary>The boot scene is build index 0 (Build Settings); test-run scenes are not in the build.</summary>
        public const int BootSceneBuildIndex = 0;

#if UNITY_EDITOR
        /// <summary>SessionState key an editor tool sets (through unity-cli) to launch another profile once; the launch that reads it erases it.</summary>
        internal const string EditorProfileIdKey = "Biome.App.ProfileIdOverride";
#endif

        [SerializeField, Tooltip("File name (no extension) of the AppProfile in a Resources folder that the launch raises.")]
        private string _profileId;

        private static IAppScope s_Retired; // shut down, its destruction still pending until the end of the frame

        /// <summary>The live root scope; null before the bootstrap and after <see cref="Shutdown"/>.</summary>
        public static IAppScope Active { get; private set; }

        /// <summary>Loads the AppProfile named by the root's id from Resources; throws naming the id when it is blank or unknown.</summary>
        public AppProfile SelectProfile()
        {
            var id = TakeProfileId();
            var profile = string.IsNullOrWhiteSpace(id) ? null : Resources.Load<AppProfile>(id);
            if (profile == null)
            {
                throw new InvalidOperationException(
                    $"AppCompositionRoot: no AppProfile with id '{id}' in Resources (the id is the profile's file name).");
            }

            return profile;
        }

        /// <summary>The asset's id; in the Editor a pending override key wins once and is erased, so the next launch is the asset's again.</summary>
        private string TakeProfileId()
        {
#if UNITY_EDITOR
            var overrideId = UnityEditor.SessionState.GetString(EditorProfileIdKey, string.Empty);
            if (overrideId.Length > 0)
            {
                UnityEditor.SessionState.EraseString(EditorProfileIdKey);
                return overrideId;
            }
#endif
            return _profileId;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Active = null;
            s_Retired = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            var root = Resources.Load<AppCompositionRoot>(ResourcePath);
            if (root == null)
            {
                throw new InvalidOperationException($"AppCompositionRoot: no asset at Resources/{ResourcePath}.");
            }

            var scope = Raise(root.SelectProfile());
            var ct = Application.exitCancellationToken;
            root.RunFlowWhenBootedAsync(scope, ct).Forget();
        }

        /// <summary>
        /// Starts the state flow (whose Init state initialises the configs) only when the game booted from the Boot
        /// scene: the active scene is checked one frame after the boot, so test runs (which start from their own scene)
        /// never start the flow. Once the flow entered its first state the scope's <see cref="IAppScope.OnInitComplete"/> runs.
        /// </summary>
        internal async UniTask RunFlowWhenBootedAsync(IAppScope scope, CancellationToken ct)
        {
            await UniTask.NextFrame(ct);
            if (SceneManager.GetActiveScene().buildIndex != BootSceneBuildIndex)
            {
                return;
            }

            await scope.Resolve<StateFlowStarter>().RunAsync(ct);
            scope.OnInitComplete();
        }

        /// <summary>
        /// Raises the scope of <paramref name="profile"/> as the root scope and returns the live instance; the scope
        /// receives the profile before it builds. Throws for a null or incomplete profile, while a root is up, and in
        /// the same frame as <see cref="Shutdown"/> (the old instance is destroyed at the end of the frame).
        /// </summary>
        internal static IAppScope Raise(AppProfile profile)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile), "AppCompositionRoot: no profile to raise.");
            }

            profile.Validate();
            if (Active != null)
            {
                throw new InvalidOperationException("AppCompositionRoot: a root scope is already up; Shutdown() first.");
            }

            var instance = profile.Scope.RaiseRoot(profile);
            if (ReferenceEquals(instance, s_Retired))
            {
                throw new InvalidOperationException(
                    "AppCompositionRoot: Raise() in the same frame as Shutdown() — the old root is destroyed at the end of the frame.");
            }

            Active = instance;
            return instance;
        }

        /// <summary>Shuts the root down: its container is disposed, and with it every scope it owns.</summary>
        internal static void Shutdown()
        {
            if (Active != null)
            {
                s_Retired = Active;
                Active.Shutdown();
            }

            Active = null;
        }
    }
}
