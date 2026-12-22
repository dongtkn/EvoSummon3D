namespace EvoSummon.Core.StateMachine
{
    public interface IUnitState
    {
        void OnEnter(int tick);

        void OnTick(int tick);

        void OnExit(int tick);
    }
}
