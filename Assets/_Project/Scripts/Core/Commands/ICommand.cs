namespace EvoSummon.Core.Commands
{
    /// <summary>
    /// Represents a discrete, deterministic player or simulation command scheduled
    /// for execution at a specific simulation tick.
    /// </summary>
    public interface ICommand
    {
        /// <summary>
        /// Gets the target simulation tick on which this command should execute.
        /// </summary>
        int ScheduledTick { get; }

        /// <summary>
        /// Applies the command mutation to the simulation state.
        /// </summary>
        void Execute();
    }
}
