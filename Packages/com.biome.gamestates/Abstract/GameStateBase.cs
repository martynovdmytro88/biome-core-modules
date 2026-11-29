using System;
using System.Threading;
using Biome.GameStates.Data;
using Cysharp.Threading.Tasks;

namespace Biome.GameStates.Abstract
{
    /// <summary>
    /// A state with lifecycle hooks: derive and override what the state needs; every default completes at once. The
    /// machine (base level) and the sub-state service (sub level) run the same order, each hook guarded in its phase:
    /// enter — <see cref="OnInit"/> (Init) · <see cref="OnEnter"/> (Start) · <see cref="OnStateLoaded"/> (Loaded);
    /// leave — <see cref="OnStateExit"/> (Stop) · <see cref="OnDestroy"/> (Unload) · <see cref="OnDispose"/> (Dispose).
    /// The persistent Init state never unloads, so it gets no <see cref="OnDestroy"/> or <see cref="OnDispose"/> from
    /// the machine. A failure of any phase is routed to the scenario handler first; <see cref="OnStateError"/> then
    /// observes it and never changes the handler's decision. A state that implements only <see cref="IGameState"/>
    /// keeps working: it gets <c>EnterAsync</c> and <c>ExitAsync</c> only. Main thread only.
    /// </summary>
    public abstract class GameStateBase : IGameState, IDisposable
    {
        private bool _initialized;
        private bool _disposed;

        /// <summary>True once <see cref="Dispose"/> has run.</summary>
        protected bool IsDisposed => _disposed;

        /// <inheritdoc />
        UniTask IGameState.EnterAsync(CancellationToken ct) => OnEnter(ct);

        /// <inheritdoc />
        UniTask IGameState.ExitAsync(CancellationToken ct) => OnStateExit(ct);

        /// <summary>
        /// The last step, synchronous: runs <see cref="OnDispose"/> once. Idempotent, because the container that created
        /// the instance may dispose it too.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            OnDispose();
        }

        /// <summary>Extra initialisation, once per instance: after the instance resolves, before <see cref="OnEnter"/>. Phase Init.</summary>
        /// <param name="ct">Cancels the initialisation.</param>
        protected virtual UniTask OnInit(CancellationToken ct)
        {
            return UniTask.CompletedTask;
        }

        /// <summary>The state's work starts; the behaviour lives here. Phase Start.</summary>
        /// <param name="ct">Cancels the entry.</param>
        protected virtual UniTask OnEnter(CancellationToken ct)
        {
            return UniTask.CompletedTask;
        }

        /// <summary>
        /// After every preparation (scene, installer, transitions, <see cref="OnEnter"/>), before the switch is recorded
        /// and notified: hide the transition screen, enable input. Phase Loaded.
        /// </summary>
        /// <param name="ct">Cancels the step.</param>
        protected virtual UniTask OnStateLoaded(CancellationToken ct)
        {
            return UniTask.CompletedTask;
        }

        /// <summary>The exit starts. Phase Stop.</summary>
        /// <param name="ct">Cancels the exit.</param>
        protected virtual UniTask OnStateExit(CancellationToken ct)
        {
            return UniTask.CompletedTask;
        }

        /// <summary>Before the state's content unloads (base level: before the scope unloads). Phase Unload.</summary>
        /// <param name="ct">Cancels the step.</param>
        protected virtual UniTask OnDestroy(CancellationToken ct)
        {
            return UniTask.CompletedTask;
        }

        /// <summary>The last step, synchronous; run once by <see cref="Dispose"/>. Phase Dispose.</summary>
        protected virtual void OnDispose()
        {
        }

        /// <summary>
        /// Observes a failure of this state, after the scenario handler ran: the phase it came from and the exception
        /// with its stack trace. Observe only — what happens next is the handler's decision; an exception thrown here is
        /// logged and dropped, a cancellation passes through.
        /// </summary>
        /// <param name="phase">The phase in which the failure happened.</param>
        /// <param name="exception">The exception that was thrown.</param>
        /// <param name="ct">Cancels the observation.</param>
        protected virtual UniTask OnStateError(StatePhase phase, Exception exception, CancellationToken ct)
        {
            return UniTask.CompletedTask;
        }

        internal UniTask RunInitAsync(CancellationToken ct)
        {
            if (_initialized)
            {
                return UniTask.CompletedTask;
            }

            _initialized = true;
            return OnInit(ct);
        }

        internal UniTask RunLoadedAsync(CancellationToken ct) => OnStateLoaded(ct);

        internal UniTask RunDestroyAsync(CancellationToken ct) => OnDestroy(ct);

        internal UniTask RunStateErrorAsync(StatePhase phase, Exception exception, CancellationToken ct) => OnStateError(phase, exception, ct);
    }
}
