namespace EvoSummon.UI.HUD
{
    public interface IEssenceHudView
    {
        void SetEssence(int currentEssence, int maxEssence);
        void SetTickDisplay(int currentTick);
    }
}
