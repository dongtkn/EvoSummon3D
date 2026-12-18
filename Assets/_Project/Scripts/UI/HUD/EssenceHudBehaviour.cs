using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EvoSummon.UI.HUD
{
    /// <summary>
    /// Dynamic uGUI HUD view displaying player Essence and simulation tick count
    /// with cached change detection and zero steady-state GC allocations.
    /// </summary>
    public sealed class EssenceHudBehaviour : MonoBehaviour, IEssenceHudView
    {
        [Header("UI References")]
        [SerializeField] private Slider _essenceSlider = null;
        [SerializeField] private TMP_Text _essenceText = null;
        [SerializeField] private TMP_Text _tickText = null;

        private int _lastCurrent = -1;
        private int _lastMax = -1;
        private int _lastTick = -1;

        public void SetEssence(int currentEssence, int maxEssence)
        {
            if (currentEssence == _lastCurrent && maxEssence == _lastMax)
            {
                return;
            }

            _lastCurrent = currentEssence;
            _lastMax = maxEssence;

            if (_essenceSlider != null)
            {
                float safeMax = maxEssence > 0 ? maxEssence : 1f;
                if (!Mathf.Approximately(_essenceSlider.maxValue, safeMax))
                {
                    _essenceSlider.minValue = 0f;
                    _essenceSlider.maxValue = safeMax;
                }

                _essenceSlider.value = Mathf.Clamp(currentEssence, 0f, safeMax);
            }

            if (_essenceText != null)
            {
                _essenceText.SetText("{0}/{1}", (float)currentEssence, (float)maxEssence);
            }
        }

        public void SetTickDisplay(int currentTick)
        {
            if (currentTick == _lastTick)
            {
                return;
            }

            _lastTick = currentTick;
            if (_tickText != null)
            {
                _tickText.SetText("T:{0}", (float)currentTick);
            }
        }
    }
}
