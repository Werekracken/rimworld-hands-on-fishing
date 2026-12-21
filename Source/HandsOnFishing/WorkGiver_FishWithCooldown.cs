using RimWorld;
using Verse;

namespace HandsOnFishing
{
    /// <summary>
    /// Odyssey's fishing work giver, but it skips colonists on a minigame cooldown.
    /// Patches/WorkGiver_Fish.xml swaps it in for the original, so no Harmony is needed.
    /// </summary>
    public class WorkGiver_FishWithCooldown : WorkGiver_Fish
    {
        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (CompFishingMinigame.IsOnFishingCooldown(pawn))
            {
                return true;
            }
            return base.ShouldSkip(pawn, forced);
        }
    }
}
