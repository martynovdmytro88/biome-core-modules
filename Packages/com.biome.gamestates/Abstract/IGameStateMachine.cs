using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Biome.GameStates.Abstract
{
    /// <summary>The public transition API of the base level. Main thread only.</summary>
    public interface IGameStateMachine
    {
        /// <summary>
        /// The current base state — entered and loaded — or null before the first switch and while a switch runs.
        /// </summary>
        Type Current { get; }

        /// <summary>
        /// The base state the running switch enters, or null when no switch runs. Set when the switch starts, before the
        /// exit of the current state; cleared when the state is recorded as <see cref="Current"/> or the switch ends
        /// without it.
        /// </summary>
        Type Pending { get; }

        /// <summary>Switches to a base state. Requests are queued and never interleave.</summary>
        /// <typeparam name="TState">The state to enter.</typeparam>
        /// <param name="ct">Cancels the switch.</param>
        UniTask SwitchAsync<TState>(CancellationToken ct)
            where TState : IGameState;
    }
}
