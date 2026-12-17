namespace EvoSummon.Core.StateMachine
{
    /// <summary>
    /// Contract for deterministic simulation unit states driven by <see cref="FiniteStateMachine"/>.
    /// </summary>
    public interface IUnitState
    {
        /// <summary>
        /// Called once when the state becomes active on the specified simulation tick.
        /// </summary>
        /// <param name="tick">The simulation tick on which the state was entered.</param>
        void OnEnter(int tick);

        /// <summary>
        /// Called on each simulation tick while this state remains active.
        /// </summary>
        /// <param name="tick">The current simulation tick.</param>
        void OnTick(int tick);

        /// <summary>
        /// Called once immediately before transitioning out of this state.
        /// </summary>
        /// <param name="tick">The simulation tick on which the state was exited.</param>
        void OnExit(int tick);
    }
}
