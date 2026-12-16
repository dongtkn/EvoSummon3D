namespace EvoSummon.UI.HUD
{
    /// <summary>
    /// Decoupled view contract for updating combat HUD essence and simulation tick indicators
    /// without coupling UI directly to simulation mutation logic.
    /// </summary>
    public interface IEssenceHudView
    {
        void SetEssence(int currentEssence, int maxEssence);
        void SetTickDisplay(int currentTick);
    }
}
