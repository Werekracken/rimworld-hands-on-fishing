using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace HandsOnFishing
{
    /// <summary>
    /// What this mod relies on about Odyssey's fishing job (JobDriver_Fish), in one place.
    /// If a game update changes the job, this is the file to check.
    /// </summary>
    public static class FishingJob
    {
        // JobDriver_Fish toils: walk to the spot, wait for a bite, land the catch. They're found
        // by name, so a game update that adds or reorders steps doesn't break the mod.
        // Tests/GameIntegrationTests checks these names against the installed game.
        public const string WaitToilName = "WaitWith";
        public const string CatchToilName = "CompleteFishingToil";
        // Where the wait toil is today, used only if the toils can't be read by name.
        private const int FallbackWaitToilIndex = 1;

        // Base Animals XP JobDriver_Fish gives per tick while waiting for a bite.
        // Only used to display what the trip has taught so far.
        private const float WaitXpPerTick = 0.025f;

        // JobDriver keeps its toils private; this is the only way to reach them.
        private static readonly FieldInfo ToilsField =
            typeof(JobDriver).GetField("toils", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>The "land the catch" toil, or null if the job doesn't look as expected.</summary>
        public static Toil FindCatchToil(JobDriver driver) => FindToil(driver, CatchToilName);

        /// <summary>True while the colonist is at the spot, waiting for a bite.</summary>
        public static bool IsWaitingForBite(JobDriver driver)
        {
            if (driver == null)
            {
                return false;
            }
            if (ToilsField?.GetValue(driver) is List<Toil> toils)
            {
                int index = driver.CurToilIndex;
                return index >= 0 && index < toils.Count && toils[index]?.debugName == WaitToilName;
            }
            return driver.CurToilIndex == FallbackWaitToilIndex;
        }

        /// <summary>
        /// Animals XP the colonist has gained so far on this trip, after learning modifiers.
        /// </summary>
        public static float XpGainedSoFar(Pawn pawn)
        {
            if (!(pawn?.jobs?.curDriver is JobDriver_Fish driver) || !IsWaitingForBite(driver))
            {
                return 0f;
            }
            SkillRecord skill = pawn.skills?.GetSkill(SkillDefOf.Animals);
            if (skill == null || skill.TotallyDisabled)
            {
                return 0f;
            }
            Toil wait = FindToil(driver, WaitToilName);
            int ticksWaited = wait != null
                ? Mathf.Max(0, wait.defaultDuration - driver.ticksLeftThisToil)
                : driver.debugTicksSpentThisToil;
            return ticksWaited * WaitXpPerTick * skill.LearnRateFactor();
        }

        private static Toil FindToil(JobDriver driver, string name)
        {
            return ToilsField?.GetValue(driver) is List<Toil> toils
                ? toils.Find(toil => toil?.debugName == name)
                : null;
        }
    }
}
