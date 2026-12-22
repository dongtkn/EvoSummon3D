using System;

namespace EvoSummon.Core.StateMachine
{
    public sealed class FiniteStateMachine
    {
        private IUnitState _currentState;
        private bool _isTransitioning;

        public IUnitState CurrentState => _currentState;

        public bool IsInitialized => _currentState != null;

        public void Initialize(IUnitState initialState, int tick)
        {
            if (initialState == null)
            {
                throw new ArgumentNullException(nameof(initialState));
            }

            if (_currentState != null || _isTransitioning)
            {
                throw new InvalidOperationException("FiniteStateMachine is already initialized or mid-transition.");
            }

            _currentState = initialState;
            _currentState.OnEnter(tick);
        }

        public void ChangeState(IUnitState nextState, int tick)
        {
            if (nextState == null)
            {
                throw new ArgumentNullException(nameof(nextState));
            }

            if (_currentState == null || _isTransitioning)
            {
                throw new InvalidOperationException("Cannot change state when uninitialized or inside OnExit.");
            }

            if (ReferenceEquals(_currentState, nextState))
            {
                return;
            }

            IUnitState previous = _currentState;
            _isTransitioning = true;
            try
            {
                previous.OnExit(tick);
                _currentState = nextState;
            }
            finally
            {
                _isTransitioning = false;
            }

            nextState.OnEnter(tick);
        }

        public void Tick(int tick)
        {
            if (_currentState == null)
            {
                throw new InvalidOperationException("Cannot tick an uninitialized FiniteStateMachine.");
            }

            _currentState.OnTick(tick);
        }

        public void Reset()
        {
            _currentState = null;
            _isTransitioning = false;
        }
    }
}
