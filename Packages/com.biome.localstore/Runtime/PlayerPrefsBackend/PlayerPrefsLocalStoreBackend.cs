using Biome.LocalStore.Abstract;
using UnityEngine;

namespace Biome.LocalStore
{
    /// <summary>
    /// The production backend: the seam mapped one to one onto <see cref="PlayerPrefs"/>. The only engine-touching
    /// code of the store. Keys arrive already prefixed; main thread only (PlayerPrefs is). Public and derivable: every
    /// member is <c>virtual</c>.
    /// </summary>
    public class PlayerPrefsLocalStoreBackend : ILocalStoreBackend
    {
        public virtual bool TryGet(string key, out string value)
        {
            if (PlayerPrefs.HasKey(key))
            {
                value = PlayerPrefs.GetString(key);
                return true;
            }

            value = null;
            return false;
        }

        public virtual void Set(string key, string value) => PlayerPrefs.SetString(key, value);
        public virtual void Delete(string key) => PlayerPrefs.DeleteKey(key);
        public virtual bool Has(string key) => PlayerPrefs.HasKey(key);
        public virtual void Save() => PlayerPrefs.Save();
    }
}
