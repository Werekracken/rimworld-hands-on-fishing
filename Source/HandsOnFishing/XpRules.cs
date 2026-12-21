using System;

namespace HandsOnFishing
{
    /// <summary>
    /// The minigame's reward rules, kept free of RimWorld code so they can be unit tested.
    /// </summary>
    public static class XpRules
    {
        /// <summary>
        /// Base Animals XP for one game, before the game's learning modifiers.
        /// A lost fight earns XP for the time the fish spent in the zone, up to a cap, so a hard
        /// effort isn't wasted. Landing the fish earns the landing amount instead. If the settings
        /// put the effort cap above it, landing pays whichever is higher, so it never pays less
        /// than losing.
        /// </summary>
        public static float BaseXp(MinigameOutcome outcome, float zoneSeconds, float xpPerZoneSecond, float effortCap, float landingXp)
        {
            float effort = Math.Min(Math.Max(0f, zoneSeconds) * xpPerZoneSecond, effortCap);
            return outcome == MinigameOutcome.Landed ? Math.Max(landingXp, effort) : effort;
        }

        /// <summary>
        /// True if the game was closed before Start or during the countdown.
        /// That counts as never having played: no rewards, no cooldown, and fishing carries on.
        /// </summary>
        public static bool WasCancelled(MinigameOutcome outcome, float playSeconds)
        {
            return outcome == MinigameOutcome.Abandoned && playSeconds <= 0f;
        }
    }
}
