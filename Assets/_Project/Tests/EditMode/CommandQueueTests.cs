using System;
using System.Collections.Generic;
using EvoSummon.Core.Commands;
using NUnit.Framework;

namespace EvoSummon.Tests.EditMode
{
    [TestFixture]
    public sealed class CommandQueueTests
    {
        private CommandQueue _queue;
        private List<int> _executionOrder;

        [SetUp]
        public void SetUp()
        {
            _queue = new CommandQueue(16);
            _executionOrder = new List<int>(16);
        }

        [Test]
        public void Enqueue_NullCommand_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _queue.Enqueue(null, 0));
        }

        [Test]
        public void Enqueue_PastTickCommand_ThrowsInvalidOperationException()
        {
            RecordingCommand pastCommand = new RecordingCommand(1, scheduledTick: 2, _executionOrder);

            Assert.Throws<InvalidOperationException>(() => _queue.Enqueue(pastCommand, currentTick: 5));
        }

        [Test]
        public void ProcessTick_SameTickCommands_ExecutesInStrictFifoOrder()
        {
            _queue.Enqueue(new RecordingCommand(101, scheduledTick: 4, _executionOrder), currentTick: 1);
            _queue.Enqueue(new RecordingCommand(202, scheduledTick: 4, _executionOrder), currentTick: 2);
            _queue.Enqueue(new RecordingCommand(303, scheduledTick: 4, _executionOrder), currentTick: 4);

            int executedCount = _queue.ProcessTick(4);

            Assert.AreEqual(3, executedCount);
            Assert.AreEqual(0, _queue.PendingCount);
            CollectionAssert.AreEqual(new[] { 101, 202, 303 }, _executionOrder);
        }

        [Test]
        public void ProcessTick_FutureCommands_RemainPendingUntilTargetTick()
        {
            _queue.Enqueue(new RecordingCommand(1, scheduledTick: 2, _executionOrder), currentTick: 0);
            _queue.Enqueue(new RecordingCommand(2, scheduledTick: 5, _executionOrder), currentTick: 0);

            int tick1Count = _queue.ProcessTick(1);
            Assert.AreEqual(0, tick1Count);
            Assert.AreEqual(2, _queue.PendingCount);

            int tick2Count = _queue.ProcessTick(2);
            Assert.AreEqual(1, tick2Count);
            Assert.AreEqual(1, _queue.PendingCount);
            CollectionAssert.AreEqual(new[] { 1 }, _executionOrder);

            int tick5Count = _queue.ProcessTick(5);
            Assert.AreEqual(1, tick5Count);
            Assert.AreEqual(0, _queue.PendingCount);
            CollectionAssert.AreEqual(new[] { 1, 2 }, _executionOrder);
        }

        [Test]
        public void ProcessTick_WhenCommandEnqueuesFutureCommandDuringExecute_PreservesChainedCommand()
        {
            RecordingCommand chainedFutureCommand = new RecordingCommand(99, scheduledTick: 4, _executionOrder);
            RecordingCommand triggerCommand = new RecordingCommand(
                10,
                scheduledTick: 3,
                _executionOrder,
                () => _queue.Enqueue(chainedFutureCommand, currentTick: 3));

            _queue.Enqueue(triggerCommand, currentTick: 1);

            int tick3Executed = _queue.ProcessTick(3);
            Assert.AreEqual(1, tick3Executed);
            Assert.AreEqual(1, _queue.PendingCount);
            CollectionAssert.AreEqual(new[] { 10 }, _executionOrder);

            int tick4Executed = _queue.ProcessTick(4);
            Assert.AreEqual(1, tick4Executed);
            Assert.AreEqual(0, _queue.PendingCount);
            CollectionAssert.AreEqual(new[] { 10, 99 }, _executionOrder);
        }

        [Test]
        public void ProcessTick_EmptyQueue_ReturnsZero()
        {
            int executedCount = _queue.ProcessTick(0);

            Assert.AreEqual(0, executedCount);
            Assert.AreEqual(0, _queue.PendingCount);
        }

        [Test]
        public void Clear_WithPendingCommands_EmptiesQueue()
        {
            _queue.Enqueue(new RecordingCommand(1, scheduledTick: 3, _executionOrder), currentTick: 0);
            _queue.Enqueue(new RecordingCommand(2, scheduledTick: 6, _executionOrder), currentTick: 0);

            _queue.Clear();

            Assert.AreEqual(0, _queue.PendingCount);
            Assert.AreEqual(0, _queue.ProcessTick(3));
            Assert.AreEqual(0, _queue.ProcessTick(6));
            CollectionAssert.IsEmpty(_executionOrder);
        }

        [Test]
        public void Enqueue_SameTickDuringProcessTick_ThrowsInvalidOperationException()
        {
            RecordingCommand sameTickCommand = new RecordingCommand(77, scheduledTick: 3, _executionOrder);
            RecordingCommand triggerCommand = new RecordingCommand(
                10,
                scheduledTick: 3,
                _executionOrder,
                () => _queue.Enqueue(sameTickCommand, currentTick: 3));

            _queue.Enqueue(triggerCommand, currentTick: 1);

            Assert.Throws<InvalidOperationException>(() => _queue.ProcessTick(3));
            Assert.AreEqual(0, _queue.PendingCount);
        }

        [Test]
        public void ProcessTick_NestedCallDuringExecute_ThrowsInvalidOperationException()
        {
            RecordingCommand triggerCommand = new RecordingCommand(
                10,
                scheduledTick: 2,
                _executionOrder,
                () => _queue.ProcessTick(2));

            _queue.Enqueue(triggerCommand, currentTick: 0);

            Assert.Throws<InvalidOperationException>(() => _queue.ProcessTick(2));
        }

        [Test]
        public void ProcessTick_WhenCommandThrows_RecoversQueueStateForNextTick()
        {
            RecordingCommand failingCommand = new RecordingCommand(
                1,
                scheduledTick: 2,
                _executionOrder,
                () => throw new InvalidOperationException("Simulated failure"));
            RecordingCommand nextTickCommand = new RecordingCommand(2, scheduledTick: 3, _executionOrder);

            _queue.Enqueue(failingCommand, currentTick: 0);
            _queue.Enqueue(nextTickCommand, currentTick: 0);

            Assert.Throws<InvalidOperationException>(() => _queue.ProcessTick(2));
            Assert.AreEqual(1, _queue.PendingCount);

            int tick3Executed = _queue.ProcessTick(3);
            Assert.AreEqual(1, tick3Executed);
            Assert.AreEqual(0, _queue.PendingCount);
            CollectionAssert.AreEqual(new[] { 1, 2 }, _executionOrder);
        }

        private sealed class RecordingCommand : ICommand
        {
            private readonly int _id;
            private readonly List<int> _executionOrder;
            private readonly Action _onExecute;

            public int ScheduledTick { get; }

            public RecordingCommand(int id, int scheduledTick, List<int> executionOrder, Action onExecute = null)
            {
                _id = id;
                ScheduledTick = scheduledTick;
                _executionOrder = executionOrder;
                _onExecute = onExecute;
            }

            public void Execute()
            {
                _executionOrder.Add(_id);
                _onExecute?.Invoke();
            }
        }
    }
}
