using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace HandsOnFishing
{
    public enum CatchKind
    {
        Nothing,
        Common,
        Uncommon,
        Toxfish,
        Rare,
        BadOutcome,
    }

    /// <summary>What the catch preview found. Icon and Label are null if it couldn't tell.</summary>
    public class CatchPreview
    {
        public readonly Texture2D Icon;
        public readonly string Label;
        public readonly CatchKind Kind;

        public CatchPreview(Texture2D icon, string label, CatchKind kind)
        {
            Icon = icon;
            Label = label;
            Kind = kind;
        }

        /// <summary>
        /// How hard this catch fights. Toxfish counts as common. A bad outcome comes from
        /// an uncommon species (piranha, marlin and so, on), so it fights like one.
        /// </summary>
        public CatchRarity Rarity
        {
            get
            {
                switch (Kind)
                {
                    case CatchKind.Rare: return CatchRarity.Rare;
                    case CatchKind.Uncommon:
                    case CatchKind.BadOutcome: return CatchRarity.Uncommon;
                    default: return CatchRarity.Common;
                }
            }
        }
    }
    /// <summary>
    /// Shows the fish the colonist will really catch, without copying any of Odyssey's
    /// catch code.
    ///
    /// When the minigame starts, we call Odyssey's own catch-rolling functions under a
    /// fixed random seed to see what would be caught. On a win, we run Odyssey's own
    /// "land the catch" step under the same seed, so it rolls the same catch.
    ///
    /// If a game update changes that step, the only effect is that the picture may not
    /// match the catch. The catch itself always comes from the game's own code.
    /// </summary>
    public static class FishingCatch
    {
        // Most seeds to try when dev mode asks for a specific kind of catch.
        private const int MaxSeedSearchTries = 3000;

        /// <summary>
        /// Rolls the catch for this seed and says what it is.
        /// Makes the same calls, in the same order, as the catch step of JobDriver_Fish.
        /// </summary>
        public static CatchPreview Preview(Pawn pawn, IntVec3 spot, int seed)
        {
            ThingDef shown = null;
            string label = null;
            CatchKind kind = CatchKind.Nothing;
            var made = new List<Thing>();

            Rand.PushState(seed);
            try
            {
                List<NegativeFishingOutcomeDef> negative = FishingUtility.GetNegativeFishingOutcomes(pawn, spot);
                List<Thing> catches = FishingUtility.GetCatchesFor(pawn, spot, animalFishing: false, out bool rare);
                made.AddRange(catches);

                if (negative != null && negative.Count > 0)
                {
                    // A bad outcome (such as a bite) replaces the catch. Show the fish responsible.
                    shown = negative.RandomElement().fishType;
                    label = shown?.LabelCap;
                    kind = CatchKind.BadOutcome;
                }
                else if (made.Count > 0)
                {
                    shown = made[0] is Corpse corpse ? corpse.InnerPawn?.def : made[0].def;
                    label = made[0].LabelNoCount.CapitalizeFirst();
                    kind = Classify(pawn, spot, made[0].def, rare);
                }
            }
            catch (Exception e)
            {
                Log.Warning($"[Hands-On Fishing] Couldn't preview the catch: {e.Message}");
                shown = null;
                label = null;
                kind = CatchKind.Nothing;
            }
            finally
            {
                Rand.PopState();
            }

            // Throw away the preview items. The real ones are made when the catch is landed.
            foreach (Thing thing in made)
            {
                try
                {
                    if (!thing.Destroyed)
                    {
                        thing.Destroy();
                    }
                }
                catch (Exception e)
                {
                    Log.Warning($"[Hands-On Fishing] Couldn't discard a preview item: {e.Message}");
                }
            }

            Texture2D icon = shown?.uiIcon;
            return new CatchPreview(icon != null && icon != BaseContent.BadTex ? icon : null, label, kind);
        }

        /// <summary>
        /// Dev mode only: tries seeds until the game's own roll gives the wanted kind of
        /// catch. Returns false if none turned up (for example, the water has no
        /// uncommon fish, or rare catches are on their 5-day cooldown).
        /// </summary>
        public static bool TryFindSeedFor(Pawn pawn, IntVec3 spot, CatchKind wanted, out int seed, out CatchPreview preview)
        {
            for (int i = 0; i < MaxSeedSearchTries; i++)
            {
                seed = Rand.Int;
                preview = Preview(pawn, spot, seed);
                if (preview.Kind == wanted)
                {
                    return true;
                }
            }
            seed = 0;
            preview = null;
            return false;
        }

        private static CatchKind Classify(Pawn pawn, IntVec3 spot, ThingDef def, bool rare)
        {
            if (rare)
            {
                return CatchKind.Rare;
            }
            if (def == ThingDefOf.Fish_Toxfish)
            {
                return CatchKind.Toxfish;
            }
            WaterBody water = spot.GetWaterBody(pawn.Map);
            if (water != null && water.UncommonFish.Contains(def))
            {
                return CatchKind.Uncommon;
            }
            return CatchKind.Common;
        }

        /// <summary>
        /// Moves the fishing job on to its "land the catch" step, running that step under
        /// the preview seed so it produces the catch that was shown.
        /// </summary>
        public static void LandCatch(JobDriver_Fish driver, int seed)
        {
            Toil catchToil = FishingJob.FindCatchToil(driver);
            Action original = catchToil?.initAction;
            if (original == null)
            {
                // Can't reach the step: land it normally. The catch may differ from the picture.
                driver.ReadyForNextToil();
                return;
            }

            Action seeded = () =>
            {
                Rand.PushState(seed);
                try
                {
                    original();
                }
                finally
                {
                    Rand.PopState();
                }
            };

            catchToil.initAction = seeded;
            try
            {
                // Jump straight to it, in case a game update puts other steps in between.
                driver.JumpToToil(catchToil);
            }
            finally
            {
                // Toils are pooled and reused once the job ends, so only undo our change
                // if the toil still holds it.
                if (catchToil.initAction == seeded)
                {
                    catchToil.initAction = original;
                }
            }
        }
    }
}
