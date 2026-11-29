using System;
using System.Collections.Generic;
using Biome.GameStates.Abstract;
using Biome.GameStates.Config;

namespace Biome.App
{
    /// <summary>
    /// The table of the base states the app can declare, by state type, as data: a state, its installer and its own scope
    /// registrations (<see cref="StateService"/>). A flow lists states by type name; <see cref="Declare"/> returns the
    /// entries the flow lists. Nothing here looks at the flow's name, and nothing names a container type.
    /// </summary>
    public static class AppStateCatalog
    {
        /// <summary>One catalogue entry: the state type, its installer type (or null) and its own scope registrations.</summary>
        public sealed class Entry
        {
            private Entry(Type state, Type installer, IReadOnlyList<StateService> services)
            {
                State = state;
                Installer = installer;
                Services = services;
            }

            /// <summary>The state type.</summary>
            public Type State { get; }

            /// <summary>The state's installer type; null when it has none.</summary>
            public Type Installer { get; }

            /// <summary>The registrations of the state's own scope.</summary>
            public IReadOnlyList<StateService> Services { get; }

            /// <summary>An entry of <typeparamref name="TState"/> with its installer <typeparamref name="TInstaller"/>.</summary>
            public static Entry Of<TState, TInstaller>(params StateService[] services)
                where TState : class, IGameState
                where TInstaller : class, IStateInstaller
                => new Entry(typeof(TState), typeof(TInstaller), services ?? Array.Empty<StateService>());

            /// <summary>An entry of <typeparamref name="TState"/> with no installer.</summary>
            public static Entry Of<TState>(params StateService[] services)
                where TState : class, IGameState
                => new Entry(typeof(TState), null, services ?? Array.Empty<StateService>());
        }

        private static readonly Entry[] s_app =
        {
            Entry.Of<InitState, InitStateInstaller>(StateService.Type<IStateScenarioHandler, DefaultStateScenarioHandler>()),
            Entry.Of<EmergencyState, EmergencyStateInstaller>(),
        };

        /// <summary>
        /// The entries of exactly the states <paramref name="flow"/> lists, in its order, taken from the app entries and
        /// from <paramref name="variantEntries"/> (a variant entry wins). Throws <see cref="InvalidOperationException"/>
        /// naming the flow and the state when a listed state has no entry.
        /// </summary>
        public static IReadOnlyList<Entry> Declare(GameStatesFlowConfig flow, IReadOnlyList<Entry> variantEntries = null)
        {
            if (flow == null)
            {
                throw new ArgumentNullException(nameof(flow));
            }

            var table = new Dictionary<Type, Entry>();
            foreach (var entry in s_app)
            {
                table[entry.State] = entry;
            }

            if (variantEntries != null)
            {
                foreach (var entry in variantEntries)
                {
                    table[entry.State] = entry;
                }
            }

            var declared = new List<Entry>();
            foreach (var listed in flow.States)
            {
                var type = GameStatesFlowConfig.ResolveState(listed.StateType);
                if (type == null || !table.TryGetValue(type, out var entry))
                {
                    throw new InvalidOperationException($"Flow '{flow.Name}': the state '{listed.StateType}' has no entry in the app state catalogue.");
                }

                declared.Add(entry);
            }

            return declared;
        }
    }
}
