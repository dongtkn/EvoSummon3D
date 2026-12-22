using System;
using System.Collections.Generic;

namespace EvoSummon.Core.Commands
{
    public sealed class CommandQueue
    {
        private readonly List<ICommand> _pending;
        private readonly List<ICommand> _dueCommands;
        private bool _isProcessingTick;
        private int _activeProcessingTick;

        public int PendingCount => _pending.Count;

        public CommandQueue(int initialCapacity = 32)
        {
            int capacity = initialCapacity > 0 ? initialCapacity : 32;
            _pending = new List<ICommand>(capacity);
            _dueCommands = new List<ICommand>(capacity);
        }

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

        public void Clear()
        {
            _pending.Clear();
            _dueCommands.Clear();
        }
    }
}
