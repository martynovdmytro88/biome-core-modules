using System;
using Biome.GameStates.Data;

namespace Biome.GameStates.Abstract
{
    /// <summary>
    /// The notifications port of GameStates: the machine and the sub-state service report what happened here and never
    /// publish to a bus. The default implementation raises plain C# events; a host with a bus registers its own bridge in
    /// its place. Called on the main thread.
    /// </summary>
    public interface IStateNotifications
    {
        /// <summary>A switch finished: <paramref name="to"/> is now the current state of its level. It never drives the switch.</summary>
        /// <param name="from">The state that was left, or null.</param>
        /// <param name="to">The state that was entered.</param>
        /// <param name="level">The level the switch happened on.</param>
        void StateSwitched(Type from, Type to, StateLevel level);

        /// <summary>A state failed in one of its phases; called after the scenario handler ran, also when it threw.</summary>
        /// <param name="state">The state that failed.</param>
        /// <param name="level">The level of the failed state.</param>
        /// <param name="phase">The phase in which the failure happened.</param>
        /// <param name="exception">The exception that was thrown, with its stack trace.</param>
        void StateFailed(Type state, StateLevel level, StatePhase phase, Exception exception);
    }
}
