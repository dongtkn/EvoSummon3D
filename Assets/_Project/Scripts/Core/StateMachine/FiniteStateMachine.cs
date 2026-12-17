using System;

namespace EvoSummon.Core.StateMachine
{
    /// <summary>
    /// Pure C# deterministic finite state machine with zero steady-state heap allocations.
    /// Guards against corrupting transitions inside <see cref="IUnitState.OnExit"/> while
    /// permitting clean chained transitions inside <see cref="IUnitState.OnEnter"/> and <see cref="IUnitState.OnTick"/>.
    /// </summary>
    public sealed class FiniteStateMachine
    {
        private IUnitState _currentState;
        private bool _isTransitioning;

        /// <summary>
        /// Gets the active state, or <c>null</c> when uninitialized or reset.
        /// </summary>
        public IUnitState CurrentState => _currentState;

        /// <summary>
        /// Gets whether the state machine currently holds an active state.
        /// </summary>
        public bool IsInitialized => _currentState != null;

        /// <summary>
        /// Sets the initial state and invokes <see cref="IUnitState.OnEnter"/> on <paramref name="tick"/>.
        /// </summary>
        /// <param name="initialState">The initial state to enter. Must not be <c>null</c>.</param>
        /// <param name="tick">The simulation tick at initialization.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="initialState"/> is <c>null</c>.</exception>
        /// <exception cref="InvalidOperationException">Thrown when already initialized or currently mid-exit transition.</exception>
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

        /// <summary>
        /// Transitions from the active state to <paramref name="nextState"/> on <paramref name="tick"/>.
        /// Re-entering the exact same state instance is a no-op.
        /// </summary>
        /// <param name="nextState">The destination state. Must not be <c>null</c>.</param>
        /// <param name="tick">The simulation tick on which the transition occurs.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="nextState"/> is <c>null</c>.</exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when uninitialized or invoked re-entrantly while <see cref="IUnitState.OnExit"/> is executing.
        /// </exception>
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

        /// <summary>
        /// Advances the active state by one simulation tick.
        /// </summary>
        /// <param name="tick">The current simulation tick.</param>
        /// <exception cref="InvalidOperationException">Thrown when the state machine is not initialized.</exception>
        public void Tick(int tick)
        {
            if (_currentState == null)
            {
                throw new InvalidOperationException("Cannot tick an uninitialized FiniteStateMachine.");
            }

            _currentState.OnTick(tick);
        }

        /// <summary>
        /// Clears the active state and transition guard so the instance can be reused cleanly.
        /// </summary>
        public void Reset()
        {
            _currentState = null;
            _isTransitioning = false;
        }
    }
}
