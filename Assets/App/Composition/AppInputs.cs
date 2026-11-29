using System;
using Biome.Configs.Config;
using Biome.GameStates.Config;
using Biome.LocalStore;
using Biome.LocalStore.Abstract;
using Biome.LocalStore.Config;
using Biome.PlayerData;
using Biome.PlayerData.Data;

namespace Biome.App
{
    /// <summary>
    /// The host inputs of the plugged modules (the manifests' <c>inputs</c>), built from a profile's values: the
    /// generated module list (<c>AppModules</c>) reads them through the expressions of <c>di.json</c>. No container type.
    /// A host writes here the types its LocalStore registry holds and its limits.
    /// </summary>
    public class AppInputs
    {
        /// <summary>Creates the inputs over the profile's environment and a copy of its flow.</summary>
        /// <exception cref="ArgumentNullException">A value is null.</exception>
        /// <exception cref="InvalidOperationException">The flow names no known first state.</exception>
        public AppInputs(EnvironmentConfig environment, GameStatesFlowConfig flow)
        {
            Environment = environment ?? throw new ArgumentNullException(nameof(environment));
            Flow = flow ?? throw new ArgumentNullException(nameof(flow));
            Descriptors = new ConfigFlowDescriptorProvider(flow);
        }

        /// <summary>The configs environment (Configs: <c>IConfigsEnvironment</c>).</summary>
        public EnvironmentConfig Environment { get; }

        /// <summary>The flow the profile runs.</summary>
        public GameStatesFlowConfig Flow { get; }

        /// <summary>The scene keys and the first state of the flow (GameStates: <c>IBaseStateDescriptorProvider</c>).</summary>
        public ConfigFlowDescriptorProvider Descriptors { get; }

        /// <summary>The types the LocalStore registry holds (LocalStore: <c>ILocalStoreRegistry</c>); PlayerData first.</summary>
        public virtual ILocalStoreRegistry LocalStoreRegistry =>
            new DictionaryLocalStoreRegistry().Add<PlayerDataRecord>(PlayerDataStoreEntry.Key, PlayerDataStoreEntry.Version);

        /// <summary>The LocalStore limits (LocalStore: <c>LocalStoreLimits</c>); still placeholders.</summary>
        public virtual LocalStoreLimits LocalStoreLimits => LocalStoreLimits.Placeholder;
    }
}
