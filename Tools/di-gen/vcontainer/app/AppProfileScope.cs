using System;
using System.Collections.Generic;
using Biome.Configs.Config;
using Biome.GameStates.Config;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Biome.App.Generated
{
    /// <summary>
    /// The VContainer implementation of <see cref="IAppScope"/>: a profile's scope, raised as VContainer's root scope —
    /// one instance in DontDestroyOnLoad, the parent of every scene <see cref="LifetimeScope"/> with no setup, disposed
    /// when it is destroyed (quit / leaving play mode). The <see cref="VContainerSettings"/> it needs is created in code,
    /// so the project carries no settings asset. The environment and the state flow sit side by side on the variant's
    /// prefab; <see cref="Compose"/> registers a copy of the flow, the plugged modules (<see cref="AppModules"/>) over the
    /// host inputs (<see cref="AppInputs"/>), then the states over that copy. A variant differs by the values on its
    /// prefab, by <see cref="DeclareStates"/> and by the hooks.
    /// </summary>
    public abstract class AppProfileScope : LifetimeScope, IAppScope
    {
        private static AppProfile s_Pending;
        private static VContainerSettings s_Settings;

        [SerializeField] private EnvironmentConfig _environment;
        [SerializeField] private GameStatesFlowConfigSO _flow;

        /// <summary>The environment config this scope boots with, held by reference.</summary>
        public EnvironmentConfig Environment => _environment;

        /// <inheritdoc />
        public AppProfile Profile { get; private set; }

        /// <summary>
        /// Gives the next scope that awakes its profile. The root is instantiated and activated in one call that
        /// offers no hook before <c>Awake</c>, so the hand-over is held for the length of the returned scope.
        /// </summary>
        internal static IDisposable Handover(AppProfile profile)
        {
            s_Pending = profile;
            return new PendingScope();
        }

        /// <inheritdoc />
        public IAppScope RaiseRoot(AppProfile profile)
        {
            if (s_Settings == null)
            {
                s_Settings = ScriptableObject.CreateInstance<VContainerSettings>();
                s_Settings.hideFlags = HideFlags.DontUnloadUnusedAsset;
            }

            s_Settings.RootLifetimeScope = this;
            using (Handover(profile))
            {
                return (IAppScope)s_Settings.GetOrCreateRootLifetimeScopeInstance();
            }
        }

        /// <inheritdoc />
        public T Resolve<T>() => Container.Resolve<T>();

        /// <inheritdoc />
        public void Shutdown() => Destroy(gameObject);

        /// <inheritdoc />
        public virtual void OnLoad()
        {
        }

        /// <inheritdoc />
        public virtual void OnInit()
        {
        }

        /// <inheritdoc />
        public virtual void OnInitComplete()
        {
        }

        /// <summary>
        /// Registers the profile's composition: a copy of the flow, the plugged modules over the host inputs, then the
        /// states the flow lists. Throws <see cref="InvalidOperationException"/> naming the prefab when the environment or
        /// the flow is missing, or naming the flow when it fails validation. The registration test calls it on the prefab.
        /// </summary>
        public void Compose(IContainerBuilder builder)
        {
            if (builder == null)
            {
                throw new ArgumentNullException(nameof(builder));
            }

            if (_environment == null)
            {
                throw new InvalidOperationException($"{name}: the scope has no environment config.");
            }

            if (_flow == null)
            {
                throw new InvalidOperationException($"{name}: the scope has no state flow asset.");
            }

            var flow = _flow.ToConfig();
            flow.Validate();
            builder.RegisterInstance(flow);
            var inputs = CreateInputs(_environment, flow);
            foreach (var installer in Installers(inputs))
            {
                installer.Install(builder);
            }

            var variantEntries = new List<AppStateCatalog.Entry>();
            DeclareStates(variantEntries);
            new AppStatesInstaller(flow, inputs.Descriptors, AppStateCatalog.Declare(flow, variantEntries)).Install(builder);
            builder.RegisterBuildCallback(resolver =>
            {
                if (resolver.TryResolve<IFlowScenario>(out var scenario))
                {
                    scenario.Initialize();
                }
            });
        }

        /// <summary>The host inputs of the plugged modules over this profile's values. A variant overrides it to change them.</summary>
        protected virtual AppInputs CreateInputs(EnvironmentConfig environment, GameStatesFlowConfig flow) => new AppInputs(environment, flow);

        /// <summary>The module installers, in installation order. A variant overrides this only to change the list.</summary>
        protected virtual IEnumerable<IInstaller> Installers(AppInputs inputs) => AppModules.Installers(inputs);

        /// <summary>Adds the states of this variant that the app catalogue does not know. The base declares none.</summary>
        protected virtual void DeclareStates(ICollection<AppStateCatalog.Entry> states)
        {
        }

        protected override void Awake()
        {
            if (Profile == null)
            {
                Profile = s_Pending;
            }

            if (Profile != null)
            {
                OnLoad();
            }

            base.Awake();
            if (Container != null)
            {
                OnInit();
            }
        }

        protected sealed override void Configure(IContainerBuilder builder)
        {
            if (Profile == null)
            {
                throw new InvalidOperationException($"{GetType().Name}: the scope was built without a profile; raise it through the composition root.");
            }

            Compose(builder);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_Pending = null;
            s_Settings = null;
        }

        private sealed class PendingScope : IDisposable
        {
            public void Dispose() => s_Pending = null;
        }
    }
}
