using System;
using System.Collections.Generic;
using Biome.Assets.Abstract;

namespace Biome.Assets
{
    /// <summary>
    /// The owner of the context tree: the global context plus every top-level context it handed out. Disposing it
    /// (the scope's disposal) unloads them all. The base implementation: public and derivable; <see cref="CreateContext"/>
    /// and <see cref="Dispose"/> are <c>virtual</c>. <see cref="AssetsFactory"/> is the default creation point.
    /// </summary>
    public class AssetsService : IAssetsService, IDisposable
    {
        private readonly RefStore _store;
        private readonly IAssetBackend _backend;
        private readonly AssetsContext _global;
        private readonly List<AssetsContext> _contexts = new List<AssetsContext>();

        public AssetsService(IAssetBackend backend)
        {
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
            _store = new RefStore(backend);
            _global = new AssetsContext(_store, backend, null);
        }

        public virtual IAssetsContext GlobalContext => _global;

        /// <summary>The store shared by every context of this service.</summary>
        protected RefStore Store => _store;

        /// <summary>The backend this service loads through.</summary>
        protected IAssetBackend Backend => _backend;

        public virtual IAssetsContext CreateContext()
        {
            _contexts.RemoveAll(c => c.IsClosed);
            var context = new AssetsContext(_store, _backend, null);
            _contexts.Add(context);
            return context;
        }

        public virtual void Dispose()
        {
            foreach (AssetsContext context in _contexts.ToArray())
            {
                context.Unload();
            }

            _contexts.Clear();
            _global.Unload();
        }
    }
}
