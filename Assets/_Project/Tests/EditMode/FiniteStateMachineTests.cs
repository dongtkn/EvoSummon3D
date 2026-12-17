using System;
using System.Collections.Generic;
using EvoSummon.Core.StateMachine;
using NUnit.Framework;

namespace EvoSummon.Tests.EditMode
{
    [TestFixture]
    public sealed class FiniteStateMachineTests
    {
        private FiniteStateMachine _fsm;
        private List<string> _log;

        [SetUp]
        public void SetUp()
        {
            _fsm = new FiniteStateMachine();
            _log = new List<string>(16);
        }

        [Test]
        public void Initialize_NullState_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _fsm.Initialize(null, 0));
            Assert.IsFalse(_fsm.IsInitialized);
        }

        [Test]
        public void Initialize_ValidState_SetsActiveAndCallsOnEnter()
        {
            RecordingState idle = new RecordingState("Idle", _log);
            _fsm.Initialize(idle, tick: 3);

            Assert.IsTrue(_fsm.IsInitialized);
            Assert.AreSame(idle, _fsm.CurrentState);
            CollectionAssert.AreEqual(new[] { "Idle.Enter:3" }, _log);
        }

        [Test]
        public void Initialize_WhenAlreadyInitialized_ThrowsInvalidOperationException()
        {
            RecordingState idle = new RecordingState("Idle", _log);
            RecordingState move = new RecordingState("Move", _log);
            _fsm.Initialize(idle, 0);

            Assert.Throws<InvalidOperationException>(() => _fsm.Initialize(move, 1));
            Assert.AreSame(idle, _fsm.CurrentState);
        }

        [Test]
        public void Uninitialized_ChangeStateAndTick_ThrowInvalidOperationException()
        {
            RecordingState idle = new RecordingState("Idle", _log);

            Assert.IsFalse(_fsm.IsInitialized);
            Assert.IsNull(_fsm.CurrentState);
            Assert.Throws<InvalidOperationException>(() => _fsm.ChangeState(idle, 0));
            Assert.Throws<InvalidOperationException>(() => _fsm.Tick(0));
        }

        [Test]
        public void ChangeState_NullState_ThrowsArgumentNullException()
        {
            _fsm.Initialize(new RecordingState("Idle", _log), 0);
            Assert.Throws<ArgumentNullException>(() => _fsm.ChangeState(null, 1));
        }

        [Test]
        public void ChangeState_DifferentState_CallsOnExitBeforeOnEnterWithTick()
        {
            RecordingState idle = new RecordingState("Idle", _log);
            RecordingState attack = new RecordingState("Attack", _log);
            _fsm.Initialize(idle, tick: 1);

            _fsm.ChangeState(attack, tick: 4);
            _fsm.Tick(tick: 5);

            Assert.AreSame(attack, _fsm.CurrentState);
            CollectionAssert.AreEqual(new[] { "Idle.Enter:1", "Idle.Exit:4", "Attack.Enter:4", "Attack.Tick:5" }, _log);
        }

        [Test]
        public void ChangeState_SameStateInstance_IsNoOp()
        {
            RecordingState idle = new RecordingState("Idle", _log);
            _fsm.Initialize(idle, tick: 0);
            _fsm.ChangeState(idle, tick: 2);

            Assert.AreSame(idle, _fsm.CurrentState);
            CollectionAssert.AreEqual(new[] { "Idle.Enter:0" }, _log);
        }

        [Test]
        public void Tick_WhenOnTickTriggersChangeState_TransitionsCleanly()
        {
            RecordingState chase = new RecordingState("Chase", _log);
            RecordingState idle = new RecordingState("Idle", _log, onTick: tick => _fsm.ChangeState(chase, tick));

            _fsm.Initialize(idle, tick: 0);
            _fsm.Tick(tick: 7);

            Assert.AreSame(chase, _fsm.CurrentState);
            CollectionAssert.AreEqual(new[] { "Idle.Enter:0", "Idle.Tick:7", "Idle.Exit:7", "Chase.Enter:7" }, _log);
        }

        [Test]
        public void ChangeState_WhenOnEnterTriggersChainedChangeState_TransitionsCleanly()
        {
            RecordingState idle = new RecordingState("Idle", _log);
            RecordingState finalState = new RecordingState("Final", _log);
            RecordingState bridge = new RecordingState("Bridge", _log, onEnter: tick => _fsm.ChangeState(finalState, tick));

            _fsm.Initialize(idle, tick: 0);
            _fsm.ChangeState(bridge, tick: 2);

            Assert.AreSame(finalState, _fsm.CurrentState);
            CollectionAssert.AreEqual(
                new[] { "Idle.Enter:0", "Idle.Exit:2", "Bridge.Enter:2", "Bridge.Exit:2", "Final.Enter:2" },
                _log);
        }

        [Test]
        public void ChangeState_ReentrantInsideOnExit_ThrowsAndRecoversGuard()
        {
            RecordingState targetA = new RecordingState("TargetA", _log);
            RecordingState targetB = new RecordingState("TargetB", _log);
            RecordingState corrupt = new RecordingState("Corrupt", _log, onExit: tick => _fsm.ChangeState(targetB, tick));

            _fsm.Initialize(corrupt, tick: 0);
            Assert.Throws<InvalidOperationException>(() => _fsm.ChangeState(targetA, tick: 1));
            Assert.AreSame(corrupt, _fsm.CurrentState);

            _fsm.Reset();
            _fsm.Initialize(new RecordingState("Clean", _log), tick: 2);
            _fsm.ChangeState(targetA, tick: 3);
            Assert.AreSame(targetA, _fsm.CurrentState);
        }

        [Test]
        public void Reset_ClearsStateAndAllowsReinitialization()
        {
            RecordingState first = new RecordingState("First", _log);
            RecordingState second = new RecordingState("Second", _log);

            _fsm.Initialize(first, tick: 0);
            _fsm.Reset();

            Assert.IsFalse(_fsm.IsInitialized);
            Assert.IsNull(_fsm.CurrentState);
            Assert.Throws<InvalidOperationException>(() => _fsm.Tick(1));

            _fsm.Initialize(second, tick: 5);
            Assert.IsTrue(_fsm.IsInitialized);
            Assert.AreSame(second, _fsm.CurrentState);
        }

        private sealed class RecordingState : IUnitState
        {
            private readonly string _name;
            private readonly List<string> _log;
            private readonly Action<int> _onEnter;
            private readonly Action<int> _onTick;
            private readonly Action<int> _onExit;

            public RecordingState(string name, List<string> log, Action<int> onEnter = null, Action<int> onTick = null, Action<int> onExit = null)
            {
                _name = name;
                _log = log;
                _onEnter = onEnter;
                _onTick = onTick;
                _onExit = onExit;
            }

            public void OnEnter(int tick) { _log.Add(_name + ".Enter:" + tick); _onEnter?.Invoke(tick); }
            public void OnTick(int tick) { _log.Add(_name + ".Tick:" + tick); _onTick?.Invoke(tick); }
            public void OnExit(int tick) { _log.Add(_name + ".Exit:" + tick); _onExit?.Invoke(tick); }
        }
    }
}
