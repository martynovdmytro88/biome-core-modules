using System;
using System.Collections.Generic;
using Biome.Configs.Abstract;
using Biome.Configs.Fakes;
using Biome.GameStates;
using Biome.GameStates.Abstract;
using Biome.LocalStore;
using Biome.LocalStore.Abstract;
using Biome.LocalStore.Fakes;
using Biome.PlayerData.Abstract;
using Biome.PlayerData.Fakes;

namespace Biome.App.Tests
{
    /// <summary>The installer of <see cref="TestInitState"/>: it loads nothing and registers the fakes of its scope.</summary>
    public sealed class TestInitStateInstaller : StateInstallerBase
    {
        /// <inheritdoc />
        protected override IReadOnlyList<IStateInstaller> Dependents => Array.Empty<IStateInstaller>();

        /// <summary>The fakes of the Init state scope: an in-memory store, player data and configs, one per scope.</summary>
        public static IReadOnlyList<StateService> Fakes()
        {
            return new[]
            {
                StateService.Factory<ILocalStoreService>(() => InMemoryLocalStore.Create(new DictionaryLocalStoreRegistry())),
                StateService.Factory<IPlayerDataService>(() => new InMemoryPlayerDataService()),
                StateService.Factory<IConfigsService>(() => new FakeConfigsService(Array.Empty<IConfigLoader>(), Array.Empty<object>())),
            };
        }
    }
}
