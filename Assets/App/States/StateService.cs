using System;

namespace Biome.App
{
    /// <summary>
    /// One registration of a base state's own scope, as data: a face over an implementation the container constructs, or a
    /// face over a DI-free factory. The <c>di</c> variant turns it into its container's scoped registration
    /// (<see cref="IStateServiceSink"/>); the App core names no container type.
    /// </summary>
    public abstract class StateService
    {
        /// <summary>A face over an implementation the container constructs, one per state scope.</summary>
        public static StateService Type<TFace, TImpl>()
            where TFace : class
            where TImpl : class, TFace
            => new TypeService<TFace, TImpl>();

        /// <summary>A face over a factory with no dependencies, called once per state scope.</summary>
        /// <exception cref="ArgumentNullException">The factory is null.</exception>
        public static StateService Factory<TFace>(Func<TFace> create)
            where TFace : class
            => new FactoryService<TFace>(create ?? throw new ArgumentNullException(nameof(create)));

        /// <summary>Hands this registration to <paramref name="sink"/>.</summary>
        public abstract void Accept(IStateServiceSink sink);

        private sealed class TypeService<TFace, TImpl> : StateService
            where TFace : class
            where TImpl : class, TFace
        {
            public override void Accept(IStateServiceSink sink) => sink.Type<TFace, TImpl>();
        }

        private sealed class FactoryService<TFace> : StateService
            where TFace : class
        {
            private readonly Func<TFace> _create;

            public FactoryService(Func<TFace> create) => _create = create;

            public override void Accept(IStateServiceSink sink) => sink.Factory(_create);
        }
    }

    /// <summary>The receiver of <see cref="StateService"/> registrations: the <c>di</c> variant's state scope builder.</summary>
    public interface IStateServiceSink
    {
        /// <summary>Registers <typeparamref name="TImpl"/> as <typeparamref name="TFace"/> in the state scope.</summary>
        void Type<TFace, TImpl>()
            where TFace : class
            where TImpl : class, TFace;

        /// <summary>Registers <typeparamref name="TFace"/> over <paramref name="create"/> in the state scope.</summary>
        void Factory<TFace>(Func<TFace> create)
            where TFace : class;
    }
}
