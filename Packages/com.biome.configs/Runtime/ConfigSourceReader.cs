using System;
using System.Collections.Generic;
using System.Threading;
using Biome.Configs.Abstract;
using Cysharp.Threading.Tasks;

namespace Biome.Configs
{
    /// <summary>
    /// Routes a read to the reader of the source kind. Owns the readers it is given: <see cref="Dispose"/> disposes
    /// each of them that is <see cref="IDisposable"/>.
    /// </summary>
    public sealed class ConfigSourceReader : IConfigSourceReader, IDisposable
    {
        private readonly Dictionary<ConfigSourceKind, IConfigSourceReader> _readers = new();
        private bool _disposed;

        /// <summary>
        /// Creates the dispatcher over one reader per kind. Throws <see cref="ArgumentNullException"/> when
        /// <paramref name="readers"/> is null and <see cref="ArgumentException"/> when one of them is null.
        /// </summary>
        public ConfigSourceReader(IReadOnlyDictionary<ConfigSourceKind, IConfigSourceReader> readers)
        {
            if (readers == null)
            {
                throw new ArgumentNullException(nameof(readers));
            }

            foreach (KeyValuePair<ConfigSourceKind, IConfigSourceReader> pair in readers)
            {
                if (pair.Value == null)
                {
                    throw new ArgumentException($"The reader of the '{pair.Key}' kind is null.", nameof(readers));
                }

                _readers.Add(pair.Key, pair.Value);
            }
        }

        /// <summary>
        /// Reads through the reader of <see cref="ConfigSource.Kind"/> and passes its exceptions on. Throws
        /// <see cref="ArgumentException"/> for a kind with no reader and <see cref="ObjectDisposedException"/>
        /// after <see cref="Dispose"/>.
        /// </summary>
        public async UniTask<T> ReadAsync<T>(ConfigSource source, CancellationToken ct) where T : class
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(ConfigSourceReader));
            }

            if (!_readers.TryGetValue(source.Kind, out IConfigSourceReader reader))
            {
                throw new ArgumentException($"No config source reader for the '{source.Kind}' kind.", nameof(source));
            }

            return await reader.ReadAsync<T>(source, ct);
        }

        /// <summary>Disposes the owned readers once.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            foreach (IConfigSourceReader reader in _readers.Values)
            {
                (reader as IDisposable)?.Dispose();
            }
        }
    }
}
