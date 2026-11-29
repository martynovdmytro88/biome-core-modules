using System;
using System.Collections.Generic;
using System.Threading;
using Biome.GameStates.Abstract;
using Biome.GameStates.Data;
using Cysharp.Threading.Tasks;

namespace Biome.GameStates
{
    /// <summary>
    /// Guards a phase and routes its failure: log, then the scenario handler, then the failing state's own
    /// <c>OnStateError</c> (a <see cref="GameStateBase"/> only; observe only), then the notifications port. A
    /// cancellation is not a failure and passes through.
    /// </summary>
    internal sealed class StateErrorRouter
    {
        private readonly IStateNotifications _notifications;
        private readonly StateSwitchLogger _logger;

        public StateErrorRouter(IStateNotifications notifications, StateSwitchLogger logger)
        {
            _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public UniTask<bool> GuardAsync(
            Type state,
            StateLevel level,
            StatePhase phase,
            IStateScenarioHandler handler,
            Func<CancellationToken, UniTask> action,
            CancellationToken ct)
        {
            return GuardAsync(state, null, level, phase, handler, action, ct);
        }

        /// <param name="instance">The failing state's instance when it exists; a <see cref="GameStateBase"/> observes the failure.</param>
        public async UniTask<bool> GuardAsync(
            Type state,
            IGameState instance,
            StateLevel level,
            StatePhase phase,
            IStateScenarioHandler handler,
            Func<CancellationToken, UniTask> action,
            CancellationToken ct)
        {
            try
            {
                await action(ct);
                return true;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                await RouteAsync(new StateFailure(state, level, phase, exception), instance as GameStateBase, handler, ct);
                return false;
            }
        }

        public async UniTask<bool> RunTransitionsAsync(
            IReadOnlyList<IStateTransition> transitions,
            Type from,
            Type to,
            StateLevel level,
            IStateScenarioHandler handler,
            CancellationToken ct)
        {
            for (var i = 0; i < transitions.Count; i++)
            {
                var transition = transitions[i];
                if (!transition.Applies(from, to))
                {
                    continue;
                }

                var ok = await GuardAsync(to, level, StatePhase.Transition, handler, token => transition.RunAsync(from, to, token), ct);
                if (!ok)
                {
                    return false;
                }
            }

            return true;
        }

        private async UniTask RouteAsync(StateFailure failure, GameStateBase observer, IStateScenarioHandler handler, CancellationToken ct)
        {
            _logger.Failed(failure);
            try
            {
                try
                {
                    if (handler != null)
                    {
                        await handler.HandleAsync(failure, ct);
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception handlerException)
                {
                    _logger.HandlerFailed(failure, handlerException);
                }

                if (observer != null)
                {
                    try
                    {
                        await observer.RunStateErrorAsync(failure.Phase, failure.Exception, ct);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception observerException)
                    {
                        _logger.ObserverFailed(failure, observerException);
                    }
                }
            }
            finally
            {
                _notifications.StateFailed(failure.State, failure.Level, failure.Phase, failure.Exception);
            }
        }
    }
}
