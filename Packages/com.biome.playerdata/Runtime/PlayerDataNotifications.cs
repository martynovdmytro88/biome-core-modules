using System;
using Biome.PlayerData.Abstract;

namespace Biome.PlayerData
{
    /// <summary>
    /// The default <see cref="IPlayerDataNotifications"/>: raises a plain C# event, so a host without a bus subscribes to
    /// it and needs nothing more. Derive to add behaviour, or register a bridge in its place. Main thread only.
    /// </summary>
    public class PlayerDataNotifications : IPlayerDataNotifications
    {
        /// <summary>Raised by <see cref="Changed"/>: the stored player-data record has changed.</summary>
        public event Action PlayerDataChanged;

        /// <inheritdoc />
        public virtual void Changed()
        {
            PlayerDataChanged?.Invoke();
        }
    }
}
