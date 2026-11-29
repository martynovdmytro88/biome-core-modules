using System;
using System.Collections.Generic;
using Biome.Assets.Abstract;
using Biome.GameStates.Abstract;

namespace Biome.GameStates
{
    /// <summary>The default creation point of the machine: the base <see cref="GameStateMachine"/> over the host's seams.</summary>
    public static class GameStatesFactory
    {
        /// <summary>
        /// One <see cref="IGameStateMachine"/>: every base state gets a child of the global assets context, its scope from
        /// <paramref name="scopes"/> and reports through <paramref name="notifications"/>.
        /// </summary>
        /// <param name="scopes">Creates the scope of each base state (the host's container).</param>
        /// <param name="descriptors">Tells which state is Init and where the scenes are.</param>
        /// <param name="assets">The assets service; its global context is the root of the states' contexts.</param>
        /// <param name="notifications">Receives the switches and the failures.</param>
        /// <param name="logSink">Receives the tagged switch lines; the Unity console when null.</param>
        /// <param name="transitions">The pluggable steps between exit and entry; may be null.</param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        public static IGameStateMachine CreateMachine(
            IStateScopeFactory scopes,
            IBaseStateDescriptorProvider descriptors,
            IAssetsService assets,
            IStateNotifications notifications,
            IStateLogSink logSink = null,
            IReadOnlyList<IStateTransition> transitions = null)
        {
            if (assets == null)
            {
                throw new ArgumentNullException(nameof(assets));
            }

            return new GameStateMachine(scopes, descriptors, assets.GlobalContext, notifications, logSink ?? new UnityStateLogSink(), transitions);
        }
    }
}
