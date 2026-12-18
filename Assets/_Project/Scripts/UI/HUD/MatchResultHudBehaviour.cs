using System;
using EvoSummon.Core.Match;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EvoSummon.UI.HUD
{
    /// <summary>
    /// End-of-match overlay displaying Victory or Defeat and dispatching restart requests.
    /// </summary>
    public sealed class MatchResultHudBehaviour : MonoBehaviour
    {
        private const string VictoryLabel = "VICTORY";
        private const string DefeatLabel = "DEFEAT";

        [Header("UI References")]
        [SerializeField] private GameObject _panelRoot = null;
        [SerializeField] private TMP_Text _titleText = null;
        [SerializeField] private Button _restartButton = null;

        public event Action OnRestartClicked;

        private UnityAction _handleRestartDelegate;

        private void Awake() => _handleRestartDelegate = HandleRestartClicked;

        private void OnEnable()
        {
            if (_restartButton == null) return;
            if (_handleRestartDelegate == null) _handleRestartDelegate = HandleRestartClicked;
            _restartButton.onClick.AddListener(_handleRestartDelegate);
        }

        private void OnDisable()
        {
            if (_restartButton != null && _handleRestartDelegate != null)
                _restartButton.onClick.RemoveListener(_handleRestartDelegate);
        }

        private void OnDestroy()
        {
            OnRestartClicked = null;
            _handleRestartDelegate = null;
        }

        public void Show(MatchPhase phase)
        {
            if (phase == MatchPhase.Playing) { Hide(); return; }
            if (_titleText != null) _titleText.text = phase == MatchPhase.Victory ? VictoryLabel : DefeatLabel;
            if (_panelRoot != null && !_panelRoot.activeSelf) _panelRoot.SetActive(true);
        }

        public void Hide()
        {
            if (_panelRoot != null && _panelRoot.activeSelf) _panelRoot.SetActive(false);
        }

        private void HandleRestartClicked() => OnRestartClicked?.Invoke();
    }
}
