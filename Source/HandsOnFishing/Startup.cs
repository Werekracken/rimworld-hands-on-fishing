using RimWorld;
using UnityEngine;
using Verse;

namespace HandsOnFishing
{
    [DefOf]
    public static class HOF_DefOf
    {
        public static ThoughtDef HOF_LandedByHand;

        static HOF_DefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(HOF_DefOf));
        }
    }

    [StaticConstructorOnStartup]
    public static class HOF_Textures
    {
        // Odyssey's own fishing-zone icon. It is loaded from the game, not copied into this mod.
        public static readonly Texture2D GizmoIcon = ContentFinder<Texture2D>.Get("UI/Designators/ZoneCreate_Fishing");
    }

    /// <summary>
    /// Adds the minigame comp to every humanlike race (vanilla humans and modded races)
    /// after defs load. This avoids XML patches per race and needs no Harmony.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class CompInjector
    {
        static CompInjector()
        {
            int added = 0;
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def.race == null || !def.race.Humanlike)
                {
                    continue;
                }
                if (def.HasComp<CompFishingMinigame>())
                {
                    continue;
                }
                def.comps.Add(new CompProperties_FishingMinigame());
                added++;
            }
            if (Prefs.DevMode)
            {
                Log.Message($"[Hands-On Fishing] Added the fishing minigame to {added} humanlike race(s).");
            }
            CheckFishingWorkGiver();
        }

        /// <summary>
        /// The cooldown relies on Patches/WorkGiver_Fish.xml. If another mod loaded later
        /// swaps in its own work giver, say so, instead of the cooldown silently not working.
        /// </summary>
        private static void CheckFishingWorkGiver()
        {
            WorkGiverDef fish = DefDatabase<WorkGiverDef>.GetNamedSilentFail("Fish");
            if (fish != null && !typeof(WorkGiver_FishWithCooldown).IsAssignableFrom(fish.giverClass))
            {
                Log.Warning($"[Hands-On Fishing] Another mod replaced the fishing work giver with {fish.giverClass?.FullName}. "
                    + "The minigame still works, but colonists may go back to fishing during the cooldown. "
                    + "Loading Hands-On Fishing after that mod should fix it.");
            }
        }
    }
}
