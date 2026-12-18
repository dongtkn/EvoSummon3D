using System;
using System.Collections.Generic;
using EvoSummon.Core.Cards;
using EvoSummon.Core.Combat;
using EvoSummon.Core.Commands;
using EvoSummon.Core.Evolution;
using EvoSummon.Core.Match;
using EvoSummon.Core.Simulation;
using EvoSummon.Core.Stats;
using EvoSummon.Data.Cards;
using EvoSummon.Data.Evolution;
using EvoSummon.Presentation.Input;
using EvoSummon.Presentation.Pooling;
using EvoSummon.Presentation.Simulation;
using EvoSummon.Presentation.Units;
using EvoSummon.UI.HUD;
using UnityEngine;

namespace EvoSummon.Bootstrap
{
    /// <summary>
    /// Coordinates match state, Essence regen, deck cycling, evolution resolution, pooled commands, and HUD updates (0 B GC).
    /// </summary>
    public sealed class ArenaMatchCoordinator : IDisposable
    {
        private readonly CommandQueue _commandQueue;
        private readonly SimulationTickerBehaviour _simulationTicker;
        private readonly ArenaBootstrapper _bootstrapper;
        private readonly ArenaCardInputBehaviour _cardInput;
        private readonly HandHudBehaviour _handHud;
        private readonly EssenceHudBehaviour _essenceHud;
        private readonly MatchResultHudBehaviour _matchResultHud;
        private readonly IReadOnlyList<EvolutionRuleEntry> _evolutionRules;
        private readonly Dictionary<int, CardDefinitionSO> _cardById;
        private readonly DeckSystem _deckSystem;
        private readonly EssenceResource _essence;
        private readonly EvolutionResolver _evolutionResolver;
        private readonly MatchStateTracker _matchState;
        private readonly ObjectPool<PlayCardCommand> _commandPool;
        private readonly PlayCardCommand.ExecuteHandler _handlePlayCardDelegate;
        private readonly Action<MatchPhase> _handleMatchEndedDelegate;
        private int _lastProcessedTick;
        private bool _disposed;

        public MatchStateTracker MatchState => _matchState;
        public EssenceResource Essence => _essence;
        public DeckSystem Deck => _deckSystem;

        public ArenaMatchCoordinator(
            CommandQueue commandQueue, SimulationTickerBehaviour simulationTicker, ArenaBootstrapper bootstrapper,
            ArenaCardInputBehaviour cardInput, HandHudBehaviour handHud, EssenceHudBehaviour essenceHud,
            MatchResultHudBehaviour matchResultHud, CardDefinitionSO[] deckCards, EvolutionGraphSO evolutionGraph,
            int startingEssence = 4, int maxEssence = 10, float essenceRegenPerTick = 0.05f,
            int initialNexusHp = 1000, int deckSeed = 0)
        {
            _commandQueue = commandQueue ?? throw new ArgumentNullException(nameof(commandQueue));
            _simulationTicker = simulationTicker ?? throw new ArgumentNullException(nameof(simulationTicker));
            _bootstrapper = bootstrapper ?? throw new ArgumentNullException(nameof(bootstrapper));
            if (deckCards == null || deckCards.Length == 0) throw new ArgumentException("Deck cards required.", nameof(deckCards));
            _cardInput = cardInput; _handHud = handHud; _essenceHud = essenceHud; _matchResultHud = matchResultHud;
            _evolutionRules = evolutionGraph != null ? evolutionGraph.Rules : null;

            _cardById = new Dictionary<int, CardDefinitionSO>(deckCards.Length);
            List<int> deckIds = new List<int>(deckCards.Length);
            for (int i = 0; i < deckCards.Length; i++) if (deckCards[i] != null) { _cardById[deckCards[i].CardId] = deckCards[i]; deckIds.Add(deckCards[i].CardId); }
            if (deckIds.Count == 0) throw new ArgumentException("Deck contains no valid CardDefinitionSO.", nameof(deckCards));

            _deckSystem = new DeckSystem((_handHud != null && _handHud.SlotCount > 0) ? _handHud.SlotCount : 4, deckSeed);
            _deckSystem.Initialize(deckIds);
            int safeMax = maxEssence > 0 ? maxEssence : 10;
            int safeStart = startingEssence < 0 ? 0 : (startingEssence > safeMax ? safeMax : startingEssence);
            float safeRegen = (essenceRegenPerTick >= 0f && !float.IsInfinity(essenceRegenPerTick) && !float.IsNaN(essenceRegenPerTick)) ? essenceRegenPerTick : 0.05f;
            _essence = new EssenceResource(safeMax, safeStart, safeRegen);
            _evolutionResolver = new EvolutionResolver(32);
            RegisterEvolutionRules();

            int safeHp = initialNexusHp > 0 ? initialNexusHp : 1000;
            _matchState = new MatchStateTracker(safeHp, safeHp);
            _handleMatchEndedDelegate = HandleMatchEnded; _matchState.OnMatchEnded += _handleMatchEndedDelegate;
            _handlePlayCardDelegate = HandlePlayCardCommand;
            _commandPool = new ObjectPool<PlayCardCommand>(CreateCommandInstance, null, null, 16);
            _commandPool.Prewarm(16);
            ResetHudState();
        }

        public void Tick(int processedTick)
        {
            if (_disposed) return;
            _lastProcessedTick = processedTick;
            if (_matchState.Phase != MatchPhase.Playing) { if (_essenceHud != null) _essenceHud.SetTickDisplay(processedTick); return; }
            bool essenceChanged = _essence.Tick();
            RefreshEssenceHud(processedTick);
            if (essenceChanged) RefreshHandHud();
        }

        public void HandleCardDropped(int slotIndex, Vector2 screenPos)
        {
            if (_disposed || _cardInput == null || !TryGetAffordableSlotCard(slotIndex, out CardDefinitionSO card)) return;
            if (!_cardInput.TryPickArena(screenPos, out SimVector2 worldPos, out int hitUnitId)) return;
            if (card.Category == CardCategory.EvolutionCatalyst && hitUnitId <= 0) return;
            PlayCardCommand command = _commandPool.Rent();
            command.Configure(_simulationTicker.CurrentTick, slotIndex, worldPos, hitUnitId);
            _simulationTicker.ScheduleCommand(command);
        }

        public void RestartMatch()
        {
            if (_disposed) return;
            _bootstrapper.ClearAllUnits(); _commandQueue.Clear(); _simulationTicker.Initialize(_commandQueue);
            _matchState.Reset(); _essence.Reset(); _deckSystem.Reset(); _lastProcessedTick = 0;
            _bootstrapper.ResetCombat();
            ResetHudState();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _matchState.OnMatchEnded -= _handleMatchEndedDelegate;
            _commandPool.Clear(); _evolutionResolver.Clear(); _cardById.Clear();
        }

        private PlayCardCommand CreateCommandInstance() => new PlayCardCommand(_handlePlayCardDelegate);

        private void HandlePlayCardCommand(int handSlotIndex, SimVector2 targetPos, int targetUnitId, PlayCardCommand command)
        {
            try { if (!_disposed) ExecuteCardPlay(handSlotIndex, targetPos, targetUnitId); }
            finally { if (!_disposed && command != null) _commandPool.Return(command); }
        }

        private void ExecuteCardPlay(int handSlotIndex, SimVector2 targetPos, int targetUnitId)
        {
            if (!TryGetAffordableSlotCard(handSlotIndex, out CardDefinitionSO card)) return;
            if (card.Category == CardCategory.Summon)
            {
                if (card.SummonStats == null || !_essence.TrySpend(card.EssenceCost)) return;
                _deckSystem.TryPlayHandSlot(handSlotIndex, out _); _bootstrapper.SpawnUnit(card.SummonStats, targetPos);
            }
            else if (card.Category == CardCategory.EvolutionCatalyst && targetUnitId > 0
                && _bootstrapper.TryGetActiveUnit(targetUnitId, out UnitView unit)
                && unit.Team == TeamId.Player && unit.Stats != null)
            {
                int fromTier = unit.CurrentTier;
                if (!_evolutionResolver.TryResolve((int)unit.Stats.Archetype, fromTier, (int)card.CatalystAffinity, out int nextTier, out StatModifier bonus)
                    || !_essence.TrySpend(card.EssenceCost)) return;
                _deckSystem.TryPlayHandSlot(handSlotIndex, out _);
                ResolveEvolutionVisual(unit.Stats.Archetype, fromTier, card.CatalystAffinity, out Color tint, out float scale);
                unit.ApplyEvolutionVisual(nextTier, tint, scale, unit.Stats, bonus);
                _bootstrapper.NotifyUnitEvolved(unit.UnitId, bonus);
            }
            else return;
            RefreshEssenceHud(_lastProcessedTick); RefreshHandHud();
        }

        private bool TryGetAffordableSlotCard(int slotIndex, out CardDefinitionSO card)
        {
            card = null;
            if (_matchState.Phase != MatchPhase.Playing) return false;
            int cardId = _deckSystem.GetHandCardId(slotIndex);
            return cardId != DeckSystem.EmptySlotCardId && _cardById.TryGetValue(cardId, out card) && card != null && _essence.CanSpend(card.EssenceCost);
        }

        private void RegisterEvolutionRules()
        {
            if (_evolutionRules == null) return;
            for (int i = 0; i < _evolutionRules.Count; i++)
            {
                EvolutionRuleEntry r = _evolutionRules[i];
                if (r.FromTier >= EvolutionResolver.MinTier && r.FromTier < EvolutionResolver.MaxTier && r.ToTier > r.FromTier && r.ToTier <= EvolutionResolver.MaxTier)
                    _evolutionResolver.RegisterRule((int)r.Archetype, r.FromTier, (int)r.CatalystAffinity, r.ToTier, r.ToStatModifier());
            }
        }

        private void ResolveEvolutionVisual(UnitArchetype archetype, int fromTier, ElementAffinity catalyst, out Color tint, out float scale)
        {
            if (_evolutionRules != null)
                for (int i = 0; i < _evolutionRules.Count; i++)
                    if (_evolutionRules[i].Archetype == archetype && _evolutionRules[i].FromTier == fromTier && _evolutionRules[i].CatalystAffinity == catalyst)
                    { tint = _evolutionRules[i].TintColor; scale = _evolutionRules[i].ScaleMultiplier > 0f ? _evolutionRules[i].ScaleMultiplier : 1f; return; }
            tint = Color.white; scale = 1f;
        }

        private void ResetHudState() { if (_matchResultHud != null) _matchResultHud.Hide(); RefreshEssenceHud(0); RefreshHandHud(); }
        private void RefreshEssenceHud(int tick) { if (_essenceHud != null) { _essenceHud.SetEssence(_essence.Current, _essence.Max); _essenceHud.SetTickDisplay(tick); } }
        private void HandleMatchEnded(MatchPhase phase) { if (_matchResultHud != null) _matchResultHud.Show(phase); }

        private void RefreshHandHud()
        {
            if (_handHud == null) return;
            int slotCount = _handHud.SlotCount < _deckSystem.HandSize ? _handHud.SlotCount : _deckSystem.HandSize;
            for (int i = 0; i < slotCount; i++)
            {
                int cardId = _deckSystem.GetHandCardId(i);
                CardDefinitionSO card = cardId != DeckSystem.EmptySlotCardId && _cardById.TryGetValue(cardId, out CardDefinitionSO found) ? found : null;
                _handHud.SetSlot(i, card, card != null && _essence.CanSpend(card.EssenceCost));
            }
        }
    }
}
