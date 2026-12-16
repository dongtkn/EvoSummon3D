using System;
using EvoSummon.Core.Commands;
using UnityEngine;

namespace EvoSummon.Presentation.Simulation
{
    /// <summary>
    /// Bridges Unity's variable frame delta time to deterministic simulation ticks
    /// and drives the injected core <see cref="CommandQueue"/> with zero steady-state GC allocations.
    /// </summary>
    public sealed class SimulationTickerBehaviour : MonoBehaviour
    {
        public event Action<int> OnTickAdvanced;

        [Header("Simulation Timing")]
        [Min(0.001f)]
        [SerializeField] private float _tickIntervalSeconds = 0.05f;
        [Min(1)]
        [SerializeField] private int _maxTicksPerFrame = 4;

        private CommandQueue _commandQueue;
        private float _accumulator;
        private int _currentTick;
        private int _lastTickExecutedCount;

        public int CurrentTick => _currentTick;
        public int LastTickExecutedCount => _lastTickExecutedCount;

        public void Initialize(CommandQueue commandQueue)
        {
            if (commandQueue == null)
            {
                throw new ArgumentNullException(nameof(commandQueue));
            }

            _commandQueue = commandQueue;
            _accumulator = 0f;
            _currentTick = 0;
            _lastTickExecutedCount = 0;
        }

        private void OnDisable()
        {
            _accumulator = 0f;
        }

        private void OnDestroy()
        {
            OnTickAdvanced = null;
            _commandQueue = null;
        }

        private void Update()
        {
            if (_commandQueue == null || _tickIntervalSeconds <= 0f)
            {
                return;
            }

            _accumulator += Time.deltaTime;
            int ticksProcessedThisFrame = 0;

            while (_accumulator >= _tickIntervalSeconds && ticksProcessedThisFrame < _maxTicksPerFrame)
            {
                _accumulator -= _tickIntervalSeconds;
                AdvanceSingleTick();
                ticksProcessedThisFrame++;
            }
        }

        public void ScheduleCommand(ICommand command)
        {
            if (_commandQueue == null)
            {
                throw new InvalidOperationException("SimulationTickerBehaviour must be initialized before scheduling commands.");
            }

            _commandQueue.Enqueue(command, _currentTick);
        }

        private void AdvanceSingleTick()
        {
            int processedTick = _currentTick;
            _lastTickExecutedCount = _commandQueue.ProcessTick(processedTick);
            _currentTick++;
            OnTickAdvanced?.Invoke(processedTick);
        }
    }
}
