using System;
using System.Collections.Generic;

namespace EvoSummon.Core.Commands
{
    /// <summary>
    /// Deterministic, tick-indexed command queue for <c>EvoSummon.Core</c>.
    /// Uses two pre-allocated buffers to keep steady-state tick processing at 0 B heap allocations
    /// while guarding against nested <see cref="ProcessTick"/> calls and stranding same-tick re-entrant commands.
    /// </summary>
    public sealed class CommandQueue
    {
        private readonly List<ICommand> _pending;
        private readonly List<ICommand> _dueCommands;
        private bool _isProcessingTick;
        private int _activeProcessingTick;

        /// <summary>
        /// Gets the number of unexecuted commands currently waiting in the queue.
        /// </summary>
        public int PendingCount => _pending.Count;

        /// <summary>
        /// Initializes a new <see cref="CommandQueue"/> with pre-allocated buffer capacity
        /// to avoid runtime heap allocations during steady-state tick processing.
        /// </summary>
        /// <param name="initialCapacity">Initial capacity reserved for pending commands.</param>
        public CommandQueue(int initialCapacity = 32)
        {
            int capacity = initialCapacity > 0 ? initialCapacity : 32;
            _pending = new List<ICommand>(capacity);
            _dueCommands = new List<ICommand>(capacity);
        }

        /// <summary>
        /// Enqueues a command to be executed on <see cref="ICommand.ScheduledTick"/>.
        /// </summary>
        /// <param name="command">The command to enqueue. Must not be <c>null</c>.</param>
        /// <param name="currentTick">The current simulation tick.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="command"/> is <c>null</c>.</exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when <c>command.ScheduledTick &lt; currentTick</c>, or when called re-entrantly during
        /// <see cref="ProcessTick"/> with <c>command.ScheduledTick &lt;= activeTick</c>.
        /// </exception>
        public void Enqueue(ICommand command, int currentTick)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            if (command.ScheduledTick < currentTick)
            {
                throw new InvalidOperationException("Cannot enqueue a command scheduled for a past tick.");
            }

            if (_isProcessingTick && command.ScheduledTick <= _activeProcessingTick)
            {
                throw new InvalidOperationException(
                    "Cannot enqueue a command for the active or earlier tick while ProcessTick is executing; schedule it for a future tick.");
            }

            _pending.Add(command);
        }

        /// <summary>
        /// Executes all commands scheduled for <paramref name="currentTick"/> in strict FIFO enqueue order,
        /// preserving commands scheduled for future ticks and any future commands enqueued re-entrantly during execution.
        /// Allocates 0 B on the managed heap during steady-state execution.
        /// </summary>
        /// <param name="currentTick">The simulation tick being processed.</param>
        /// <returns>The total number of commands executed during this tick.</returns>
        /// <exception cref="InvalidOperationException">Thrown when invoked re-entrantly while another <see cref="ProcessTick"/> is active.</exception>
        public int ProcessTick(int currentTick)
        {
            if (_isProcessingTick)
            {
                throw new InvalidOperationException("Cannot invoke ProcessTick re-entrantly while a tick is already executing.");
            }

            if (_pending.Count == 0)
            {
                return 0;
            }

            _dueCommands.Clear();

            int writeIndex = 0;
            int pendingCount = _pending.Count;
            for (int i = 0; i < pendingCount; i++)
            {
                ICommand command = _pending[i];
                if (command.ScheduledTick == currentTick)
                {
                    _dueCommands.Add(command);
                }
                else
                {
                    _pending[writeIndex] = command;
                    writeIndex++;
                }
            }

            if (writeIndex < pendingCount)
            {
                _pending.RemoveRange(writeIndex, pendingCount - writeIndex);
            }

            int executedCount = 0;
            _isProcessingTick = true;
            _activeProcessingTick = currentTick;
            try
            {
                for (int i = 0; i < _dueCommands.Count; i++)
                {
                    _dueCommands[i].Execute();
                    executedCount++;
                }
            }
            finally
            {
                _dueCommands.Clear();
                _isProcessingTick = false;
            }

            return executedCount;
        }

        /// <summary>
        /// Removes all pending commands from the queue while keeping already allocated buffer capacity.
        /// </summary>
        public void Clear()
        {
            _pending.Clear();
            _dueCommands.Clear();
        }
    }
}
