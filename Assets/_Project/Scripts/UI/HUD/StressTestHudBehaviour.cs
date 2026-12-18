using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EvoSummon.UI.HUD
{
    /// <summary>
    /// uGUI HUD control for triggering 60+ unit combat stress tests and displaying active unit count (0 B GC).
    /// </summary>
    public sealed class StressTestHudBehaviour : MonoBehaviour
    {
        [SerializeField] private Button _stressButton = null;
        [Min(2)]
        [SerializeField] private int _spawnCount = 60;
        [SerializeField] private TMP_Text _countText = null;

        private int _lastCount = -1;

        public event Action<int> OnStressRequested;

        private void OnEnable()
        {
            if (_stressButton != null)
            {
                _stressButton.onClick.AddListener(HandleStressClicked);
            }
        }

        private void OnDisable()
        {
            if (_stressButton != null)
            {
                _stressButton.onClick.RemoveListener(HandleStressClicked);
            }
        }

        public void SetActiveUnitCount(int count)
        {
            int safeCount = count >= 0 ? count : 0;
            if (safeCount == _lastCount) return;
            _lastCount = safeCount;

            if (_countText != null)
            {
                _countText.SetText("Units: {0}", (float)safeCount);
            }
        }

        private void HandleStressClicked()
        {
            OnStressRequested?.Invoke(_spawnCount > 0 ? _spawnCount : 60);
        }
    }
}
