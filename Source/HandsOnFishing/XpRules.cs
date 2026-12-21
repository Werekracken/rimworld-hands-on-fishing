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
        /// How much the Difficulty setting multiplies the minigame's XP. Above 100% it's the
        /// setting itself (×1.5 at 150%), so a harder minigame pays more, but only to players
        /// who still land most fish. Below 100% it falls half as fast (×0.75 at 50%), so
        /// players who need the easier setting aren't punished much, but easy is never the
        /// best way to earn XP.
        /// </summary>
        public static float DifficultyMultiplier(float difficulty)
        {
            return difficulty >= 1f ? difficulty : 1f - 0.5f * (1f - difficulty);
        }

        /// <summary>
        /// Where a skill's progress bar stands before and after gaining XP, for the result's
        /// skill bar. Fractions are of the level the skill ends on. If it levels up, the start
        /// is 0, since the earlier progress belongs to a level it has left. At the top level,
        /// the bar stops just short of full, as RimWorld's does. xpRequired gives the XP to
        /// level up from a given level, as RimWorld counts it.
        /// </summary>
        public static SkillProgress Progress(int level, float xpSinceLastLevel, float gain, Func<int, float> xpRequired, int maxLevel = 20)
        {
            float xp = Math.Max(0f, xpSinceLastLevel);
            float start = xp;
            float remaining = Math.Max(0f, gain);
            int levelsGained = 0;
            while (level < maxLevel && xp + remaining >= xpRequired(level))
            {
                remaining -= xpRequired(level) - xp;
                xp = 0f;
                start = 0f;
                level++;
                levelsGained++;
            }
            float required = xpRequired(level);
            float end = Math.Min(xp + remaining, level >= maxLevel ? required - 1f : required);
            return new SkillProgress(levelsGained, start / required, end / required);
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

    /// <summary>A skill bar before and after an XP gain. See <see cref="XpRules.Progress"/>.</summary>
    public readonly struct SkillProgress
    {
        public readonly int LevelsGained;
        public readonly float StartFraction;
        public readonly float EndFraction;

        public SkillProgress(int levelsGained, float startFraction, float endFraction)
        {
            LevelsGained = levelsGained;
            StartFraction = startFraction;
            EndFraction = endFraction;
        }
    }
}
