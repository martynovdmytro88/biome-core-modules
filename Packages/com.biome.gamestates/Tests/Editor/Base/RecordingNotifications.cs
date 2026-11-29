using System;
using System.Collections.Generic;
using Biome.GameStates.Data;
using Biome.GameStates.Events;

namespace Biome.GameStates.Editor.Tests.Base
{
    /// <summary>The port double of the fixtures: the default notifications, derived, recording every payload it raises.</summary>
    internal sealed class RecordingNotifications : StateNotifications
    {
        public List<StateSwitchedEvent> Switches { get; } = new List<StateSwitchedEvent>();

        public List<StateErrorEvent> Errors { get; } = new List<StateErrorEvent>();

        public override void StateSwitched(Type from, Type to, StateLevel level)
        {
            Switches.Add(new StateSwitchedEvent(from, to, level));
            base.StateSwitched(from, to, level);
        }

        public override void StateFailed(Type state, StateLevel level, StatePhase phase, Exception exception)
        {
            Errors.Add(new StateErrorEvent(state, level, phase, exception));
            base.StateFailed(state, level, phase, exception);
        }
    }
}
