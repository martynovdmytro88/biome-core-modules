using System;
using Biome.GameStates.Abstract;
using Biome.GameStates.Data;
using Biome.GameStates.Events;

namespace Biome.GameStates
{
    /// <summary>
    /// The default <see cref="IStateNotifications"/>: raises plain C# events carrying the <c>Events</c> payloads, so a
    /// host without a bus subscribes to them and needs nothing more. Derive to add behaviour, or register a bridge in its
    /// place. Main thread only.
    /// </summary>
    public class StateNotifications : IStateNotifications
    {
        /// <summary>Raised by <see cref="StateSwitched"/>: a switch finished.</summary>
        public event Action<StateSwitchedEvent> Switched;

        /// <summary>Raised by <see cref="StateFailed"/>: a state failed in one of its phases.</summary>
        public event Action<StateErrorEvent> Failed;

        /// <inheritdoc />
        public virtual void StateSwitched(Type from, Type to, StateLevel level)
        {
            Switched?.Invoke(new StateSwitchedEvent(from, to, level));
        }

        /// <inheritdoc />
        public virtual void StateFailed(Type state, StateLevel level, StatePhase phase, Exception exception)
        {
            Failed?.Invoke(new StateErrorEvent(state, level, phase, exception));
        }
    }
}
