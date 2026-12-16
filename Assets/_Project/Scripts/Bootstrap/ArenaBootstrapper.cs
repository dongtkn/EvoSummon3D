using EvoSummon.Core.Commands;
using EvoSummon.Presentation.Simulation;
using UnityEngine;

namespace EvoSummon.Bootstrap
{
    /// <summary>
    /// Thin Scene Composition Root that instantiates core simulation services
    /// and injects them into presentation and UI behaviours.
    /// </summary>
    public sealed class ArenaBootstrapper : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private SimulationTickerBehaviour _simulationTicker = null;

        [Header("Core Simulation Settings")]
        [SerializeField] private int _commandQueueInitialCapacity = 64;

        private CommandQueue _commandQueue;

        public CommandQueue CommandQueue => _commandQueue;

        private void Awake()
        {
            if (_simulationTicker == null)
            {
                Debug.LogError("[ArenaBootstrapper] Missing SimulationTickerBehaviour reference.", this);
                enabled = false;
                return;
            }

            int capacity = _commandQueueInitialCapacity > 0 ? _commandQueueInitialCapacity : 32;
            _commandQueue = new CommandQueue(capacity);
            _simulationTicker.Initialize(_commandQueue);
        }

        private void OnDestroy()
        {
            _commandQueue = null;
        }
    }
}
