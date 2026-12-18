using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EvoSummon.UI.HUD
{
    /// <summary>
    /// Event-driven uGUI HUD displaying Player and Enemy Nexus HP with cached delta updates (0 B GC).
    /// </summary>
    public sealed class NexusHudBehaviour : MonoBehaviour
    {
        [SerializeField] private Slider _playerSlider = null;
        [SerializeField] private Slider _enemySlider = null;
        [SerializeField] private TMP_Text _playerText = null;
        [SerializeField] private TMP_Text _enemyText = null;

        private int _lastPlayerHp = -1;
        private int _lastPlayerMax = -1;
        private int _lastEnemyHp = -1;
        private int _lastEnemyMax = -1;

        public void SetNexusHealth(int playerHp, int playerMax, int enemyHp, int enemyMax)
        {
            int safePlayerMax = playerMax > 0 ? playerMax : 1;
            int safePlayerHp = playerHp < 0 ? 0 : (playerHp > safePlayerMax ? safePlayerMax : playerHp);
            if (safePlayerHp != _lastPlayerHp || safePlayerMax != _lastPlayerMax)
            {
                _lastPlayerHp = safePlayerHp;
                _lastPlayerMax = safePlayerMax;
                if (_playerSlider != null)
                {
                    _playerSlider.maxValue = safePlayerMax;
                    _playerSlider.value = safePlayerHp;
                }
                if (_playerText != null)
                {
                    _playerText.SetText("{0}/{1}", (float)safePlayerHp, (float)safePlayerMax);
                }
            }

            int safeEnemyMax = enemyMax > 0 ? enemyMax : 1;
            int safeEnemyHp = enemyHp < 0 ? 0 : (enemyHp > safeEnemyMax ? safeEnemyMax : enemyHp);
            if (safeEnemyHp != _lastEnemyHp || safeEnemyMax != _lastEnemyMax)
            {
                _lastEnemyHp = safeEnemyHp;
                _lastEnemyMax = safeEnemyMax;
                if (_enemySlider != null)
                {
                    _enemySlider.maxValue = safeEnemyMax;
                    _enemySlider.value = safeEnemyHp;
                }
                if (_enemyText != null)
                {
                    _enemyText.SetText("{0}/{1}", (float)safeEnemyHp, (float)safeEnemyMax);
                }
            }
        }
    }
}
