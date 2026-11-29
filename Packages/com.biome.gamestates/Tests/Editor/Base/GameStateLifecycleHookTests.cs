using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Biome.GameStates.Abstract;
using Biome.GameStates.Data;
using Biome.GameStates.Events;
using Biome.GameStates.Fakes;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Biome.GameStates.Editor.Tests.Base
{
    /// <summary>
    /// The lifecycle hooks of <see cref="GameStateBase"/> on both levels: the order, the Init state, the error route
    /// (handler first, then <c>OnStateError</c> once, then the port) and the plain <see cref="IGameState"/> path.
    /// </summary>
    [TestFixture]
    public sealed class GameStateLifecycleHookTests
    {
        private static readonly StatePhase[] s_hookPhases =
        {
            StatePhase.Init, StatePhase.Start, StatePhase.Loaded, StatePhase.Stop, StatePhase.Unload, StatePhase.Dispose,
        };

        [UnityTest]
        public IEnumerator Hooks_BaseState_RunInOrderOnEnterAndLeave() => UniTask.ToCoroutine(async () =>
        {
            var h = new GameStateMachineTests.Harness();
            h.AddInit(new GameStateMachineTests.InitState(h.Journal));
            MenuHook menu = h.AddBase(new MenuHook(h.Journal));
            h.AddBase(new GameStateMachineTests.GameplayState(h.Journal));
            await h.Machine.SwitchAsync<GameStateMachineTests.InitState>(default);
            h.Journal.Clear();
            var switchesAtLoaded = -1;
            Type currentAtLoaded = typeof(void);
            menu.LoadedProbe = () =>
            {
                switchesAtLoaded = h.Notifications.Switches.Count;
                currentAtLoaded = h.Machine.Current;
            };

            await h.Machine.SwitchAsync<MenuHook>(default);

            Assert.That(h.Journal, Is.EqualTo(new[] { "Init.Exit", "MenuHook.Init", "MenuHook.Install", "MenuHook.Enter", "MenuHook.Loaded" }));
            Assert.That(switchesAtLoaded, Is.EqualTo(1), "Loaded runs before the switch is notified");
            Assert.That(currentAtLoaded, Is.Null, "Loaded runs before the switch is recorded");
            Assert.That(h.Machine.Current, Is.EqualTo(typeof(MenuHook)));
            h.Journal.Clear();

            await h.Machine.SwitchAsync<GameStateMachineTests.GameplayState>(default);

            Assert.That(
                h.Journal,
                Is.EqualTo(new[] { "MenuHook.Exit", "MenuHook.Destroy", "MenuHook.Uninstall", "MenuHook.Dispose", "Gameplay.Install", "Gameplay.Enter" }));
            Assert.That(h.Factory.ScopeOf<MenuHook>().Disposed, Is.True);
            Assert.That(menu.Errors, Is.Empty);
        });

        [UnityTest]
        public IEnumerator Hooks_SubState_RunTheSameOrder() => UniTask.ToCoroutine(async () =>
        {
            var h = new GameStateMachineTests.Harness();
            ISubStateService subs = await BootMenuAsync(h);
            AuthHook auth = h.AddSub<GameStateMachineTests.MenuState, AuthHook>(new AuthHook(h.Journal));
            h.AddSub<GameStateMachineTests.MenuState, ShopSub>(new ShopSub(h.Journal));
            h.Journal.Clear();
            var subSwitchesAtLoaded = -1;
            auth.LoadedProbe = () => subSwitchesAtLoaded = h.Notifications.Switches.Count(e => e.Level == StateLevel.Sub);

            await subs.SwitchAsync<AuthHook>(default);
            await subs.SwitchAsync<ShopSub>(default);

            Assert.That(
                h.Journal,
                Is.EqualTo(new[] { "AuthHook.Init", "AuthHook.Enter", "AuthHook.Loaded", "AuthHook.Exit", "AuthHook.Destroy", "AuthHook.Dispose", "Shop.Enter" }));
            Assert.That(subSwitchesAtLoaded, Is.EqualTo(0), "Loaded runs before the sub switch is notified");
            Assert.That(subs.Current, Is.EqualTo(typeof(ShopSub)));
        });

        [UnityTest]
        public IEnumerator Hooks_InitState_StopsButNeverDestroysOrDisposes() => UniTask.ToCoroutine(async () =>
        {
            var h = new GameStateMachineTests.Harness();
            InitHook init = h.AddInit(new InitHook(h.Journal));
            h.AddBase(new GameStateMachineTests.MenuState(h.Journal));

            await h.Machine.SwitchAsync<InitHook>(default);
            await h.Machine.SwitchAsync<GameStateMachineTests.MenuState>(default);

            Assert.That(h.Journal, Is.EqualTo(new[] { "InitHook.Init", "InitHook.Install", "InitHook.Enter", "InitHook.Loaded", "InitHook.Exit", "Menu.Install", "Menu.Enter" }));
            Assert.That(init.DisposeCount, Is.EqualTo(0));
        });

        [UnityTest]
        public IEnumerator Hooks_PlainGameState_GetsEnterAndExitOnly() => UniTask.ToCoroutine(async () =>
        {
            var h = new GameStateMachineTests.Harness();
            ISubStateService subs = await BootMenuAsync(h);
            h.AddSub<GameStateMachineTests.MenuState, ShopSub>(new ShopSub(h.Journal));
            h.AddBase(new GameStateMachineTests.GameplayState(h.Journal));

            await subs.SwitchAsync<ShopSub>(default);
            await h.Machine.SwitchAsync<GameStateMachineTests.GameplayState>(default);

            Assert.That(
                h.Journal,
                Is.EqualTo(new[] { "Init.Install", "Init.Enter", "Init.Exit", "Menu.Install", "Menu.Enter", "Shop.Enter", "Shop.Exit", "Menu.Exit", "Menu.Uninstall", "Gameplay.Install", "Gameplay.Enter" }));
            Assert.That(h.Notifications.Errors, Is.Empty);
        });

        [UnityTest]
        public IEnumerator Hooks_SubStateReentered_InitsOncePerInstance() => UniTask.ToCoroutine(async () =>
        {
            var h = new GameStateMachineTests.Harness();
            ISubStateService subs = await BootMenuAsync(h);
            h.AddSub<GameStateMachineTests.MenuState, AuthHook>(new AuthHook(h.Journal));
            h.AddSub<GameStateMachineTests.MenuState, ShopSub>(new ShopSub(h.Journal));

            await subs.SwitchAsync<AuthHook>(default);
            await subs.SwitchAsync<ShopSub>(default);
            await subs.SwitchAsync<AuthHook>(default);

            Assert.That(h.Journal.Count(line => line == "AuthHook.Init"), Is.EqualTo(1));
            Assert.That(h.Journal.Count(line => line == "AuthHook.Enter"), Is.EqualTo(2));
        });

        [Test]
        public void Dispose_CalledTwice_RunsOnDisposeOnce()
        {
            var state = new MenuHook(new List<string>());

            state.Dispose();
            state.Dispose();

            Assert.That(state.DisposeCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Error_BaseHookThrows_HandlerThenOnStateErrorOnceThenThePort(
            [ValueSource(nameof(s_hookPhases))] StatePhase phase) => UniTask.ToCoroutine(async () =>
        {
            var h = new GameStateMachineTests.Harness();
            h.AddInit(new GameStateMachineTests.InitState(h.Journal));
            MenuHook menu = h.AddBase(new MenuHook(h.Journal));
            h.AddBase(new GameStateMachineTests.GameplayState(h.Journal));
            GameStateMachineTests.RecordingHandler handler = h.SetupOf<GameStateMachineTests.InitState>().Handler;
            handler.Journal = h.Journal;
            menu.FailIn = phase;
            await h.Machine.SwitchAsync<GameStateMachineTests.InitState>(default);

            await h.Machine.SwitchAsync<MenuHook>(default);
            await h.Machine.SwitchAsync<GameStateMachineTests.GameplayState>(default);

            StateFailure failure = handler.Failures.Single();
            Assert.That(failure.State, Is.EqualTo(typeof(MenuHook)));
            Assert.That(failure.Level, Is.EqualTo(StateLevel.Base));
            Assert.That(failure.Phase, Is.EqualTo(phase));
            Assert.That(failure.Exception.StackTrace, Is.Not.Null.And.Not.Empty);
            Assert.That(menu.Errors, Is.EqualTo(new[] { phase }));
            Assert.That(h.Journal.IndexOf("Handler(" + phase + ")"), Is.LessThan(h.Journal.IndexOf("MenuHook.Error(" + phase + ")")));
            StateErrorEvent error = h.Notifications.Errors.Single();
            Assert.That(error.State, Is.EqualTo(typeof(MenuHook)));
            Assert.That(error.Phase, Is.EqualTo(phase));
            Assert.That(h.Factory.ScopeOf<MenuHook>().Disposed, Is.True);
            Assert.That(menu.DisposeCount, Is.EqualTo(1));
        });

        [UnityTest]
        public IEnumerator Error_SubHookThrows_HandlerThenOnStateErrorOnceThenThePort(
            [ValueSource(nameof(s_hookPhases))] StatePhase phase) => UniTask.ToCoroutine(async () =>
        {
            var h = new GameStateMachineTests.Harness();
            ISubStateService subs = await BootMenuAsync(h);
            AuthHook auth = h.AddSub<GameStateMachineTests.MenuState, AuthHook>(new AuthHook(h.Journal));
            h.AddSub<GameStateMachineTests.MenuState, ShopSub>(new ShopSub(h.Journal));
            GameStateMachineTests.RecordingHandler handler = h.SetupOf<GameStateMachineTests.MenuState>().Handler;
            handler.Journal = h.Journal;
            auth.FailIn = phase;

            await subs.SwitchAsync<AuthHook>(default);
            await subs.SwitchAsync<ShopSub>(default);

            StateFailure failure = handler.Failures.Single();
            Assert.That(failure.State, Is.EqualTo(typeof(AuthHook)));
            Assert.That(failure.Level, Is.EqualTo(StateLevel.Sub));
            Assert.That(failure.Phase, Is.EqualTo(phase));
            Assert.That(auth.Errors, Is.EqualTo(new[] { phase }));
            Assert.That(h.Journal.IndexOf("Handler(" + phase + ")"), Is.LessThan(h.Journal.IndexOf("AuthHook.Error(" + phase + ")")));
            StateErrorEvent error = h.Notifications.Errors.Single();
            Assert.That(error.Level, Is.EqualTo(StateLevel.Sub));
            Assert.That(error.Phase, Is.EqualTo(phase));
            Assert.That(h.SetupOf<GameStateMachineTests.InitState>().Handler.Failures, Is.Empty);
            Assert.That(auth.DisposeCount, Is.EqualTo(1));
        });

        [UnityTest]
        public IEnumerator Error_OnStateErrorThrows_IsLoggedAndChangesNothing() => UniTask.ToCoroutine(async () =>
        {
            var h = new GameStateMachineTests.Harness();
            h.AddInit(new GameStateMachineTests.InitState(h.Journal));
            MenuHook menu = h.AddBase(new MenuHook(h.Journal));
            menu.FailIn = StatePhase.Start;
            menu.ErrorFailure = new InvalidOperationException("observer");
            await h.Machine.SwitchAsync<GameStateMachineTests.InitState>(default);

            await h.Machine.SwitchAsync<MenuHook>(default);

            Assert.That(h.SetupOf<GameStateMachineTests.InitState>().Handler.Failures.Single().Phase, Is.EqualTo(StatePhase.Start));
            Assert.That(menu.Errors, Is.EqualTo(new[] { StatePhase.Start }));
            Assert.That(h.Notifications.Errors.Single().Phase, Is.EqualTo(StatePhase.Start));
            Assert.That(h.Machine.Current, Is.Null);
            Assert.That(h.Factory.ScopeOf<MenuHook>().Disposed, Is.True);
            Assert.That(h.Log.Errors, Has.Count.EqualTo(2));
            Assert.That(h.Log.Errors[1], Does.Contain("OnStateError").And.Contain("observer"));
        });

        [UnityTest]
        public IEnumerator Error_OnStateErrorCancels_TheCancellationPropagates() => UniTask.ToCoroutine(async () =>
        {
            var h = new GameStateMachineTests.Harness();
            h.AddInit(new GameStateMachineTests.InitState(h.Journal));
            MenuHook menu = h.AddBase(new MenuHook(h.Journal));
            menu.FailIn = StatePhase.Start;
            menu.ErrorFailure = new OperationCanceledException();
            await h.Machine.SwitchAsync<GameStateMachineTests.InitState>(default);

            await GameStateMachineTests.Harness.AssertThrowsAsync<OperationCanceledException>(() => h.Machine.SwitchAsync<MenuHook>(default));

            Assert.That(h.SetupOf<GameStateMachineTests.InitState>().Handler.Failures, Has.Count.EqualTo(1));
            Assert.That(h.Notifications.Errors, Has.Count.EqualTo(1));
        });

        [Test]
        public void Port_Default_RaisesThePayloadEvents()
        {
            var port = new StateNotifications();
            var switched = new List<StateSwitchedEvent>();
            var failed = new List<StateErrorEvent>();
            port.Switched += switched.Add;
            port.Failed += failed.Add;
            var exception = new InvalidOperationException("boom");

            port.StateSwitched(typeof(string), typeof(int), StateLevel.Sub);
            port.StateFailed(typeof(int), StateLevel.Base, StatePhase.Loaded, exception);

            Assert.That(switched.Single().From, Is.EqualTo(typeof(string)));
            Assert.That(switched.Single().To, Is.EqualTo(typeof(int)));
            Assert.That(switched.Single().Level, Is.EqualTo(StateLevel.Sub));
            Assert.That(failed.Single().Phase, Is.EqualTo(StatePhase.Loaded));
            Assert.That(failed.Single().Exception, Is.SameAs(exception));
        }

        [Test]
        public void Runtime_References_NoBusAndNoContainer()
        {
            string[] names = typeof(GameStateMachine).Assembly.GetReferencedAssemblies().Select(reference => reference.Name).ToArray();

            Assert.That(names.Any(name => name.StartsWith("Biome.EventBus", StringComparison.Ordinal)), Is.False, string.Join(", ", names));
            Assert.That(names.Any(name => name.StartsWith("VContainer", StringComparison.Ordinal)), Is.False, string.Join(", ", names));
        }

        [UnityTest]
        public IEnumerator Factory_CreateMachine_RunsTheBaseMachine() => UniTask.ToCoroutine(async () =>
        {
            var h = new GameStateMachineTests.Harness();
            h.AddInit(new GameStateMachineTests.InitState(h.Journal));
            var notifications = new RecordingNotifications();
            IGameStateMachine machine = GameStatesFactory.CreateMachine(
                h.Factory,
                h.Descriptors,
                Biome.Assets.AssetsFactory.Create(h.Backend),
                notifications,
                h.Log);

            await machine.SwitchAsync<GameStateMachineTests.InitState>(default);

            Assert.That(machine, Is.InstanceOf<GameStateMachine>());
            Assert.That(machine.Current, Is.EqualTo(typeof(GameStateMachineTests.InitState)));
            Assert.That(notifications.Switches.Single().To, Is.EqualTo(typeof(GameStateMachineTests.InitState)));
        });

        private static async UniTask<ISubStateService> BootMenuAsync(GameStateMachineTests.Harness h)
        {
            h.AddInit(new GameStateMachineTests.InitState(h.Journal));
            h.AddBase(new GameStateMachineTests.MenuState(h.Journal));
            await h.Machine.SwitchAsync<GameStateMachineTests.InitState>(default);
            await h.Machine.SwitchAsync<GameStateMachineTests.MenuState>(default);
            return h.Factory.ScopeOf<GameStateMachineTests.MenuState>().SubStates;
        }

        /// <summary>A recording <see cref="GameStateBase"/>: writes "&lt;TypeName&gt;.&lt;Hook&gt;" per hook, can fail in one phase.</summary>
        internal abstract class HookState : GameStateBase
        {
            private readonly string _name;
            private readonly IList<string> _journal;

            protected HookState(IList<string> journal)
            {
                _name = GetType().Name;
                _journal = journal;
            }

            public StatePhase? FailIn { get; set; }

            public Exception ErrorFailure { get; set; }

            public Action LoadedProbe { get; set; }

            public List<StatePhase> Errors { get; } = new List<StatePhase>();

            public int DisposeCount { get; private set; }

            protected override UniTask OnInit(CancellationToken ct) => Step("Init", StatePhase.Init);

            protected override UniTask OnEnter(CancellationToken ct) => Step("Enter", StatePhase.Start);

            protected override UniTask OnStateLoaded(CancellationToken ct)
            {
                LoadedProbe?.Invoke();
                return Step("Loaded", StatePhase.Loaded);
            }

            protected override UniTask OnStateExit(CancellationToken ct) => Step("Exit", StatePhase.Stop);

            protected override UniTask OnDestroy(CancellationToken ct) => Step("Destroy", StatePhase.Unload);

            protected override void OnDispose()
            {
                DisposeCount++;
                Step("Dispose", StatePhase.Dispose);
            }

            protected override UniTask OnStateError(StatePhase phase, Exception exception, CancellationToken ct)
            {
                Errors.Add(phase);
                _journal.Add(_name + ".Error(" + phase + ")");
                if (ErrorFailure != null)
                {
                    throw ErrorFailure;
                }

                return UniTask.CompletedTask;
            }

            private UniTask Step(string hook, StatePhase phase)
            {
                _journal.Add(_name + "." + hook);
                if (FailIn == phase)
                {
                    throw new InvalidOperationException(_name + " fails in " + phase);
                }

                return UniTask.CompletedTask;
            }
        }

        internal sealed class MenuHook : HookState
        {
            public MenuHook(IList<string> journal)
                : base(journal)
            {
            }
        }

        internal sealed class InitHook : HookState
        {
            public InitHook(IList<string> journal)
                : base(journal)
            {
            }
        }

        internal sealed class AuthHook : HookState
        {
            public AuthHook(IList<string> journal)
                : base(journal)
            {
            }
        }

        private sealed class ShopSub : FakeGameState
        {
            public ShopSub(IList<string> journal)
                : base("Shop", journal)
            {
            }
        }
    }
}
