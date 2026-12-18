using System;
using EvoSummon.Core.Simulation;

namespace EvoSummon.Core.Commands
{
    /// <summary>
    /// Reusable tick-scheduled command representing a player card play (summon or evolution catalyst).
    /// </summary>
    public sealed class PlayCardCommand : ICommand
    {
        /// <summary>Callback invoked when the command executes on its scheduled tick.</summary>
        public delegate void ExecuteHandler(
            int handSlotIndex,
            SimVector2 targetPos,
            int targetUnitId,
            PlayCardCommand command);

        private readonly ExecuteHandler _handler;

        /// <summary>Gets the target simulation tick for execution.</summary>
        public int ScheduledTick { get; private set; }

        /// <summary>Gets the hand slot index played by the player.</summary>
        public int HandSlotIndex { get; private set; }

        /// <summary>Gets the arena XZ coordinate targeted by the card.</summary>
        public SimVector2 TargetPos { get; private set; }

        /// <summary>Gets the target unit ID when playing an evolution catalyst, or a negative sentinel otherwise.</summary>
        public int TargetUnitId { get; private set; }

        /// <summary>Initializes a new <see cref="PlayCardCommand"/> bound to <paramref name="handler"/>.</summary>
        public PlayCardCommand(ExecuteHandler handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            _handler = handler;
        }

        /// <summary>Reconfigures command parameters so pooled instances can be reused with 0 B heap allocation.</summary>
        public void Configure(int scheduledTick, int handSlotIndex, SimVector2 targetPos, int targetUnitId)
        {
            ScheduledTick = scheduledTick;
            HandSlotIndex = handSlotIndex;
            TargetPos = targetPos;
            TargetUnitId = targetUnitId;
        }

        /// <summary>Executes the bound card-play handler.</summary>
        public void Execute()
        {
            _handler(HandSlotIndex, TargetPos, TargetUnitId, this);
        }
    }
}
