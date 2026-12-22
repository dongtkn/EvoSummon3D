using System;
using EvoSummon.Core.Simulation;

namespace EvoSummon.Core.Commands
{
    public sealed class PlayCardCommand : ICommand
    {
        public delegate void ExecuteHandler(
            int handSlotIndex,
            SimVector2 targetPos,
            int targetUnitId,
            PlayCardCommand command);

        private readonly ExecuteHandler _handler;

        public int ScheduledTick { get; private set; }

        public int HandSlotIndex { get; private set; }

        public SimVector2 TargetPos { get; private set; }

        public int TargetUnitId { get; private set; }

        public PlayCardCommand(ExecuteHandler handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            _handler = handler;
        }

        public void Configure(int scheduledTick, int handSlotIndex, SimVector2 targetPos, int targetUnitId)
        {
            ScheduledTick = scheduledTick;
            HandSlotIndex = handSlotIndex;
            TargetPos = targetPos;
            TargetUnitId = targetUnitId;
        }

        public void Execute()
        {
            _handler(HandSlotIndex, TargetPos, TargetUnitId, this);
        }
    }
}
