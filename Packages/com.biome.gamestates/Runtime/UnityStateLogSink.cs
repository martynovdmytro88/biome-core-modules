using UnityEngine;

namespace Biome.GameStates
{
    /// <summary>The default log sink of <see cref="GameStatesFactory"/>: the machine's tagged lines go to the Unity console.</summary>
    internal sealed class UnityStateLogSink : IStateLogSink
    {
        public void Info(string message)
        {
            Debug.Log(message);
        }

        public void Error(string message)
        {
            Debug.LogError(message);
        }
    }
}
