namespace EvoSummon.Core.Commands
{
    public interface ICommand
    {
        int ScheduledTick { get; }

        void Execute();
    }
}
