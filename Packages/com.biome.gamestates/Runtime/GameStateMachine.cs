using System;
using System.Collections.Generic;
using System.Threading;
using Biome.Assets.Abstract;
using Biome.GameStates.Abstract;
using Biome.GameStates.Data;
using Cysharp.Threading.Tasks;

namespace Biome.GameStates
{
    /// <summary>
    /// The orchestrator of the base level: one child scope per base state under the persistent Init scope, never two at
    /// once. A switch runs the exit of the current state, the applicable transitions, then the entry of the next.
    /// A phase failure is routed (log, the handler of the Init scope, the state's own <c>OnStateError</c>, the
    /// notifications port) and ends the switch with no current state; <see cref="Pending"/> names the state being
    /// entered for the whole switch, the failure route included; a scenario handler must not await a machine switch
    /// (start it with Forget instead), the queue is busy until the handler returns. Main thread only.
    /// <para>
    /// The phases of a base state: enter — Init (the scope opens and the state resolves; then
    /// <see cref="GameStateBase"/>'s <c>OnInit</c>) · Load (the scene, then the installer) · Start (<c>EnterAsync</c> /
    /// <c>OnEnter</c>) · Loaded (<c>OnStateLoaded</c>), then the switch is recorded and notified; leave — the current
    /// sub-state exits · Stop (<c>ExitAsync</c> / <c>OnStateExit</c>) · Unload (<c>OnDestroy</c>, then the installer and
    /// the scene) · Dispose (the state's <c>Dispose</c>, then the scope). The persistent Init state stops only. A plain
    /// <see cref="IGameState"/> gets <c>EnterAsync</c> and <c>ExitAsync</c> only. An entry that fails after the state
    /// resolved discards it: <c>OnDestroy</c>, <c>Dispose</c>, the unload and the scope's disposal run with failures
    /// logged only.
    /// </para>
    /// A project takes it as is (through <see cref="GameStatesFactory"/>), derives from it and overrides
    /// <see cref="SwitchAsync{TState}"/> · <see cref="Current"/> · <see cref="Pending"/> · <see cref="ResolveScene"/> (call the base to keep the
    /// queue and the phases), or registers its own <see cref="IGameStateMachine"/>.
    /// </summary>
    public class GameStateMachine : IGameStateMachine, IDisposable
    {
        private readonly IStateScopeFactory _factory;
        private readonly IBaseStateDescriptorProvider _descriptors;
        private readonly IAssetsContext _rootAssets;
        private readonly IStateNotifications _notifications;
        private readonly IReadOnlyList<IStateTransition> _transitions;
        private readonly StateErrorRouter _router;
        private readonly StateSwitchLogger _logger;
        private readonly StateSwitchQueue _queue = new StateSwitchQueue();
        private BaseStateScope _initScope;
        private BaseStateScope _current;
        private Type _pending;
        private bool _initStarted;
        private bool _disposed;

        /// <summary>Creates the machine.</summary>
        /// <param name="factory">Creates the scope of each base state.</param>
        /// <param name="descriptors">Tells which state is Init and where the scenes are.</param>
        /// <param name="rootAssets">The root assets context; every base state gets a child of it.</param>
        /// <param name="notifications">Receives the switches and the failures (the notifications port).</param>
        /// <param name="logSink">Receives the tagged switch lines.</param>
        /// <param name="transitions">The pluggable steps between exit and entry; may be null.</param>
        public GameStateMachine(
            IStateScopeFactory factory,
            IBaseStateDescriptorProvider descriptors,
            IAssetsContext rootAssets,
            IStateNotifications notifications,
            IStateLogSink logSink,
            IReadOnlyList<IStateTransition> transitions)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _descriptors = descriptors ?? throw new ArgumentNullException(nameof(descriptors));
            _rootAssets = rootAssets ?? throw new ArgumentNullException(nameof(rootAssets));
            _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
            _transitions = transitions ?? Array.Empty<IStateTransition>();
            _logger = new StateSwitchLogger(logSink);
            _router = new StateErrorRouter(_notifications, _logger);
        }

        /// <inheritdoc />
        public virtual Type Current => _current?.State;

        /// <inheritdoc />
        public virtual Type Pending => _pending;

        private IStateScenarioHandler InitHandler => _initScope?.ScenarioHandler;

        /// <summary>
        /// Disposes the current base state's scope, then releases the persistent Init scope (even when the first step
        /// throws; the first exception propagates). Synchronous: no state exit callback runs. A second call does
        /// nothing. After it, <see cref="SwitchAsync{TState}"/> throws <see cref="ObjectDisposedException"/>; a switch in
        /// flight disposes the scope it opened and never makes it current. The owner of the machine calls it.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            try
            {
                var current = _current;
                _current = null;
                if (current != null && !current.IsPersistent)
                {
                    current.Dispose();
                }
            }
            finally
            {
                _initScope?.ReleasePersistent();
            }
        }

        /// <inheritdoc />
        /// <exception cref="InvalidOperationException">
        /// Surfaces through the task: the Init state is requested twice, or before it any other state.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// Surfaces through the task: the machine is disposed, before the switch or while it runs.
        /// </exception>
        public virtual UniTask SwitchAsync<TState>(CancellationToken ct)
            where TState : IGameState
        {
            if (_disposed)
            {
                return UniTask.FromException(new ObjectDisposedException(GetType().Name));
            }

            var target = typeof(TState);
            return _queue.EnqueueAsync(token => SwitchCoreAsync(target, token), ct);
        }

        private async UniTask SwitchCoreAsync(Type target, CancellationToken ct)
        {
            _pending = target;
            try
            {
                await RunSwitchAsync(target, ct);
            }
            finally
            {
                _pending = null;
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }
        }

        private async UniTask RunSwitchAsync(Type target, CancellationToken ct)
        {
            ThrowIfDisposed();
            var isInit = target == _descriptors.InitState;
            if (isInit && _initStarted)
            {
                throw new InvalidOperationException($"{target.Name} is the Init state and is entered once.");
            }

            if (!isInit && !_initStarted)
            {
                throw new InvalidOperationException($"{target.Name} was requested before the Init state.");
            }

            var from = _current?.State;
            if (_current != null)
            {
                var leaving = _current;
                _current = null;
                if (!await ExitAsync(leaving, ct))
                {
                    return;
                }
            }

            if (!await _router.RunTransitionsAsync(_transitions, from, target, StateLevel.Base, InitHandler, ct))
            {
                return;
            }

            await EnterAsync(target, from, isInit, ct);
        }

        private async UniTask<bool> ExitAsync(BaseStateScope scope, CancellationToken ct)
        {
            var ok = true;
            var instance = scope.Instance;
            var hooks = instance as GameStateBase;
            try
            {
                if (!await scope.SubStates.ExitCurrentAsync(ct))
                {
                    ok = false;
                }

                if (!await _router.GuardAsync(scope.State, instance, StateLevel.Base, StatePhase.Stop, InitHandler, instance.ExitAsync, ct))
                {
                    ok = false;
                }

                if (!scope.IsPersistent)
                {
                    if (hooks != null
                        && !await _router.GuardAsync(scope.State, instance, StateLevel.Base, StatePhase.Unload, InitHandler, hooks.RunDestroyAsync, ct))
                    {
                        ok = false;
                    }

                    if (!await _router.GuardAsync(scope.State, instance, StateLevel.Base, StatePhase.Unload, InitHandler, scope.UnloadAsync, ct))
                    {
                        ok = false;
                    }
                }
            }
            finally
            {
                if (!scope.IsPersistent)
                {
                    var disposed = await _router.GuardAsync(
                        scope.State,
                        instance,
                        StateLevel.Base,
                        StatePhase.Dispose,
                        InitHandler,
                        token =>
                        {
                            try
                            {
                                hooks?.Dispose();
                            }
                            finally
                            {
                                scope.Dispose();
                            }

                            return UniTask.CompletedTask;
                        },
                        CancellationToken.None);
                    if (!disposed)
                    {
                        ok = false;
                    }
                }
            }

            return ok;
        }

        private async UniTask EnterAsync(Type target, Type from, bool isInit, CancellationToken ct)
        {
            ThrowIfDisposed();
            if (isInit)
            {
                _initStarted = true;
            }

            BaseStateScope scope = null;
            var loaded = false;
            var entered = false;
            try
            {
                var opened = await _router.GuardAsync(
                    target,
                    StateLevel.Base,
                    StatePhase.Init,
                    InitHandler,
                    token =>
                    {
                        scope = OpenScope(target, isInit);
                        return UniTask.CompletedTask;
                    },
                    ct);
                if (!opened)
                {
                    return;
                }

                var instance = scope.Instance;
                var hooks = instance as GameStateBase;
                if (hooks != null
                    && !await _router.GuardAsync(target, instance, StateLevel.Base, StatePhase.Init, InitHandler, hooks.RunInitAsync, ct))
                {
                    return;
                }

                loaded = await _router.GuardAsync(
                    target,
                    instance,
                    StateLevel.Base,
                    StatePhase.Load,
                    InitHandler,
                    token => scope.LoadAsync(ResolveScene(target, isInit), token),
                    ct);
                if (!loaded)
                {
                    return;
                }

                if (!await _router.GuardAsync(target, instance, StateLevel.Base, StatePhase.Start, InitHandler, instance.EnterAsync, ct))
                {
                    return;
                }

                if (hooks != null
                    && !await _router.GuardAsync(target, instance, StateLevel.Base, StatePhase.Loaded, InitHandler, hooks.RunLoadedAsync, ct))
                {
                    return;
                }

                ThrowIfDisposed();
                _current = scope;
                _pending = null;
                entered = true;
                _logger.BaseSwitched(from, target);
                _notifications.StateSwitched(from, target, StateLevel.Base);
            }
            finally
            {
                if (!entered)
                {
                    await DiscardAsync(scope, loaded);
                }
            }
        }

        private BaseStateScope OpenScope(Type target, bool isInit)
        {
            var subStates = new SubStateService(target, _transitions, _router, _logger, _notifications);
            var scope = new BaseStateScope(target, _rootAssets.CreateChild(), subStates, isInit);
            if (isInit)
            {
                _initScope = scope;
            }

            try
            {
                scope.Open(_factory);
            }
            catch
            {
                if (!isInit)
                {
                    scope.Dispose();
                }

                throw;
            }

            return scope;
        }

        /// <summary>The scene a base state loads, or null for none; the Init state loads none.</summary>
        /// <param name="target">The base state being entered.</param>
        /// <param name="isInit">True for the Init state.</param>
        protected virtual AssetKey? ResolveScene(Type target, bool isInit)
        {
            if (isInit)
            {
                return null;
            }

            return _descriptors.TryGetScene(target, out var sceneKey) ? sceneKey : (AssetKey?)null;
        }

        private async UniTask DiscardAsync(BaseStateScope scope, bool loaded)
        {
            if (scope == null || scope.IsPersistent)
            {
                return;
            }

            if (scope.Instance is GameStateBase hooks)
            {
                try
                {
                    await hooks.RunDestroyAsync(CancellationToken.None);
                }
                catch (Exception exception)
                {
                    _logger.CleanupFailed(scope.State, exception);
                }

                try
                {
                    hooks.Dispose();
                }
                catch (Exception exception)
                {
                    _logger.CleanupFailed(scope.State, exception);
                }
            }

            if (loaded)
            {
                try
                {
                    await scope.UnloadAsync(CancellationToken.None);
                }
                catch (Exception exception)
                {
                    _logger.CleanupFailed(scope.State, exception);
                }
            }

            try
            {
                scope.Dispose();
            }
            catch (Exception exception)
            {
                _logger.CleanupFailed(scope.State, exception);
            }
        }
    }
}
