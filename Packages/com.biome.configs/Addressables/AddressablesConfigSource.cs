using System;
using System.Collections.Generic;
using System.Threading;
using Biome.Configs.Abstract;
using Cysharp.Threading.Tasks;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using Object = UnityEngine.Object;
// The assembly's own namespace ends in "Addressables", so the engine class needs an alias.
using UnityAddressables = UnityEngine.AddressableAssets.Addressables;

namespace Biome.Configs.Addressables
{
    /// <summary>
    /// Reads a config asset by its address for <see cref="ConfigSourceKind.Addressables"/>. Main thread only. It keeps
    /// the load handle of every asset it returns until <see cref="Dispose"/>.
    /// </summary>
    public class AddressablesConfigSource : IConfigSourceReader, IDisposable
    {
        private readonly List<AsyncOperationHandle> _handles = new();
        private bool _disposed;

        /// <summary>
        /// Loads the asset at the source address as <typeparamref name="T"/>. Throws <see cref="ArgumentException"/>
        /// for another source kind, <see cref="InvalidOperationException"/> when the address is unknown, the load
        /// fails or the asset is of another type, <see cref="OperationCanceledException"/> on a cancelled token and
        /// <see cref="ObjectDisposedException"/> after <see cref="Dispose"/>.
        /// </summary>
        public virtual async UniTask<T> ReadAsync<T>(ConfigSource source, CancellationToken ct) where T : class
        {
            if (source.Kind != ConfigSourceKind.Addressables)
            {
                throw new ArgumentException($"An Addressables source cannot read a '{source.Kind}' source.", nameof(source));
            }

            ThrowIfDisposed();
            ct.ThrowIfCancellationRequested();

            IResourceLocation location = await FindLocationAsync(source.Path, typeof(T), ct);
            ThrowIfDisposed();

            AsyncOperationHandle<Object> handle = UnityAddressables.LoadAssetAsync<Object>(location);
            bool kept = false;
            try
            {
                Object loaded = await WaitAsync(handle, ct);
                ThrowIfDisposed();
                if (loaded is T asset)
                {
                    _handles.Add(handle);
                    kept = true;
                    return asset;
                }

                throw new InvalidOperationException(
                    $"The asset at address '{source.Path}' is not of type '{typeof(T).FullName}'.");
            }
            catch (Exception exception) when (IsLoadFailure(exception))
            {
                throw new InvalidOperationException(
                    $"Loading '{typeof(T).FullName}' from address '{source.Path}' failed.", exception);
            }
            finally
            {
                if (!kept && handle.IsValid())
                {
                    UnityAddressables.Release(handle);
                }
            }
        }

        /// <summary>Releases every kept handle; the loaded assets must not be used after it.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            foreach (AsyncOperationHandle handle in _handles)
            {
                if (handle.IsValid())
                {
                    UnityAddressables.Release(handle);
                }
            }

            _handles.Clear();
        }

        private static bool IsLoadFailure(Exception exception)
        {
            return exception is not OperationCanceledException && exception is not InvalidOperationException;
        }

        // Asking for the locations first keeps an unknown address quiet: a direct load would log and throw InvalidKeyException.
        private static async UniTask<IResourceLocation> FindLocationAsync(string address, Type type, CancellationToken ct)
        {
            AsyncOperationHandle<IList<IResourceLocation>> handle =
                UnityAddressables.LoadResourceLocationsAsync(address, typeof(Object));
            try
            {
                IList<IResourceLocation> locations = await WaitAsync(handle, ct);
                if (locations.Count > 0)
                {
                    return locations[0];
                }

                throw new InvalidOperationException($"No asset of type '{type.FullName}' at address '{address}'.");
            }
            finally
            {
                if (handle.IsValid())
                {
                    UnityAddressables.Release(handle);
                }
            }
        }

        private static UniTask<TResult> WaitAsync<TResult>(AsyncOperationHandle<TResult> handle, CancellationToken ct)
        {
#if UNITY_EDITOR
            if (!UnityEngine.Application.isPlaying)
            {
                return WaitInEditModeAsync(handle, ct);
            }
#endif
            return handle.ToUniTask(cancellationToken: ct);
        }

#if UNITY_EDITOR
        // Addressables completes an operation from the update hook of its scene object, which outside Play Mode runs
        // only on a player-loop update and stops for good once a Play Mode entry has destroyed the object. One frame
        // is given to the hook, with the token honoured; then the operation is completed synchronously.
        private static async UniTask<TResult> WaitInEditModeAsync<TResult>(AsyncOperationHandle<TResult> handle,
            CancellationToken ct)
        {
            if (!handle.IsDone)
            {
                UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            ct.ThrowIfCancellationRequested();
            handle.WaitForCompletion();
            if (handle.Status != AsyncOperationStatus.Succeeded)
            {
                throw handle.OperationException ?? new InvalidOperationException("The Addressables operation failed.");
            }

            return handle.Result;
        }
#endif

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(AddressablesConfigSource));
            }
        }
    }
}
