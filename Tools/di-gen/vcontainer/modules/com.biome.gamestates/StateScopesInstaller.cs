using System;
using System.Collections.Generic;
using Biome.GameStates.Abstract;
using VContainer;
using VContainer.Unity;

namespace Biome.GameStates.Installers
{
    /// <summary>
    /// The VContainer adapter of the GameStates child scopes (capability <c>child-scope</c>): the base states the host
    /// declares, each with its installer and its own scope registrations, and the <see cref="IStateScopeFactory"/> the
    /// machine takes — a scope per state, a child of the Init scope, which is a child of the app scope.
    /// </summary>
    public sealed class StateScopesInstaller : IInstaller
    {
        private readonly IBaseStateDescriptorProvider _descriptors;
        private readonly List<StateRegistration> _states = new List<StateRegistration>();

        /// <summary>Creates the installer over the descriptors of the base states.</summary>
        /// <exception cref="ArgumentNullException">The descriptors are null.</exception>
        public StateScopesInstaller(IBaseStateDescriptorProvider descriptors)
        {
            _descriptors = descriptors ?? throw new ArgumentNullException(nameof(descriptors));
        }

        /// <summary>The declared base states, in declaration order.</summary>
        public IReadOnlyList<Type> States
        {
            get
            {
                var states = new List<Type>(_states.Count);
                for (var i = 0; i < _states.Count; i++)
                {
                    states.Add(_states[i].State);
                }

                return states;
            }
        }

        /// <summary>Declares a base state with no installer; <paramref name="install"/> adds its own scope registrations.</summary>
        public StateScopesInstaller AddState<TState>(Action<IContainerBuilder> install = null)
            where TState : class, IGameState
        {
            _states.Add(new StateRegistration(typeof(TState), null, install));
            return this;
        }

        /// <summary>Declares a base state with its installer; <paramref name="install"/> adds its own scope registrations.</summary>
        public StateScopesInstaller AddState<TState, TInstaller>(Action<IContainerBuilder> install = null)
            where TState : class, IGameState
            where TInstaller : class, IStateInstaller
        {
            _states.Add(new StateRegistration(typeof(TState), typeof(TInstaller), install));
            return this;
        }

        /// <summary>Declares a base state of a type known only at run time.</summary>
        public StateScopesInstaller AddState(Type state, Type installer, Action<IContainerBuilder> install = null)
        {
            _states.Add(new StateRegistration(state, installer, install));
            return this;
        }

        /// <inheritdoc />
        public void Install(IContainerBuilder builder)
        {
            if (builder == null)
            {
                throw new ArgumentNullException(nameof(builder));
            }

            var states = new Dictionary<Type, StateRegistration>();
            for (var i = 0; i < _states.Count; i++)
            {
                states.Add(_states[i].State, _states[i]);
            }

            var descriptors = _descriptors;
            builder.Register<IStateScopeFactory>(
                resolver => new StateScopeFactory(resolver, descriptors, states),
                Lifetime.Singleton);
        }
    }
}
