using EvoSummon.Data.Units;
using UnityEngine;

namespace EvoSummon.Data.Cards
{
    /// <summary>
    /// Immutable card configuration asset describing summonable unit cards and evolution catalysts.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_Card_New", menuName = "EvoSummon/Data/Card Definition")]
    public sealed class CardDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private int _cardId = 0;
        [SerializeField] private string _displayName = null;
        [SerializeField] private CardCategory _category = CardCategory.Summon;
        [Min(0)]
        [SerializeField] private int _essenceCost = 1;

        [Header("Payload & Visuals")]
        [SerializeField] private UnitStatsSO _summonStats = null;
        [SerializeField] private ElementAffinity _catalystAffinity = ElementAffinity.Neutral;
        [SerializeField] private Color _cardColor = Color.white;

        public int CardId => _cardId;
        public string DisplayName => _displayName ?? string.Empty;
        public CardCategory Category => _category;
        public int EssenceCost => _essenceCost;
        public UnitStatsSO SummonStats => _summonStats;
        public ElementAffinity CatalystAffinity => _catalystAffinity;
        public Color CardColor => _cardColor;
    }
}
