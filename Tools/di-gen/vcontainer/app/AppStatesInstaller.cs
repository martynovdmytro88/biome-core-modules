using System;
using System.Collections.Generic;
using Biome.GameStates.Abstract;
using Biome.GameStates.Config;
using Biome.GameStates.Installers;
using VContainer;
using VContainer.Unity;

namespace Biome.App.Generated
{
    /// <summary>
    /// The VContainer composition of the one flow the app runs: the states the catalogue declared for it, each with its own
    /// scope registrations (<see cref="StateService"/> turned into scoped registrations) and the starter (not run on build)
    /// that starts the first state the flow names. The descriptors reach the container as the GameStates host input.
    /// </summary>
    public sealed class AppStatesInstaller : IInstaller
    {
        private readonly GameStatesFlowConfig _flow;
        private readonly ConfigFlowDescriptorProvider _descriptors;
        private readonly IReadOnlyList<AppStateCatalog.Entry> _entries;

        /// <summary>Creates the installer over the flow, its descriptors and the catalogue entries it lists.</summary>
        /// <exception cref="ArgumentNullException">A value is null.</exception>
        public AppStatesInstaller(GameStatesFlowConfig flow, ConfigFlowDescriptorProvider descriptors, IReadOnlyList<AppStateCatalog.Entry> entries)
        {
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
            _descriptors = descriptors ?? throw new ArgumentNullException(nameof(descriptors));
            _entries = entries ?? throw new ArgumentNullException(nameof(entries));
        }

        /// <summary>The state scopes this installer declares; built on each call.</summary>
        public StateScopesInstaller Scopes()
        {
            var scopes = new StateScopesInstaller(_descriptors);
            foreach (var entry in _entries)
            {
                scopes.AddState(entry.State, entry.Installer, ToInstall(entry.Services));
            }

            return scopes;
        }

        /// <inheritdoc />
        public void Install(IContainerBuilder builder)
        {
            var flow = _flow;
            Scopes().Install(builder);
            builder.Register(
                resolver => new StateFlowStarter(resolver.Resolve<IGameStateMachine>(), flow),
                Lifetime.Singleton);
        }

        private static Action<IContainerBuilder> ToInstall(IReadOnlyList<StateService> services)
        {
            if (services == null || services.Count == 0)
            {
                return null;
            }

            return builder =>
            {
                var sink = new ScopedSink(builder);
                foreach (var service in services)
                {
                    service.Accept(sink);
                }
            };
        }

        private sealed class ScopedSink : IStateServiceSink
        {
            private readonly IContainerBuilder _builder;

            public ScopedSink(IContainerBuilder builder) => _builder = builder;

            public void Type<TFace, TImpl>()
                where TFace : class
                where TImpl : class, TFace
                => _builder.Register<TImpl>(Lifetime.Scoped).As<TFace>();

            public void Factory<TFace>(Func<TFace> create)
                where TFace : class
                => _builder.Register<TFace>(_ => create(), Lifetime.Scoped);
        }
    }
}
