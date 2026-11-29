namespace Biome.PlayerData.Abstract
{
    /// <summary>
    /// The notifications port of PlayerData: the service reports what happened here and never publishes to a bus. The
    /// default implementation raises plain C# events; a host with a bus registers its own bridge in its place. Called on
    /// the main thread.
    /// </summary>
    public interface IPlayerDataNotifications
    {
        /// <summary>The stored player-data record has changed; called once the new record is persisted.</summary>
        void Changed();
    }
}
