using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace HandsOnFishing
{
    public class CompProperties_FishingMinigame : CompProperties
    {
        public CompProperties_FishingMinigame()
        {
            compClass = typeof(CompFishingMinigame);
        }
    }

    /// <summary>
    /// Lives on every humanlike pawn. Shows the "Play fishing minigame" button on a
    /// selected colonist who is fishing, pays out the rewards afterward, ends the
    /// fishing trip, and tracks the pawn's fishing cooldown. Can also notify the player when
    /// the pawn starts fishing.
    /// </summary>
    public class CompFishingMinigame : ThingComp
    {
        // Game tick until which this pawn won't take fishing work. 0 = no cooldown.
        private int fishingCooldownUntilTick;

        // Seed the current game's catch was previewed with. Only used while the game is open.
        private int catchSeed;

        // The last fishing job the player was notified about, so each trip notifies once. Saved, so
        // loading a game mid-trip doesn't notify again. -1 = none.
        private int notifiedJobId = -1;

        // Dev mode only: the kind of catch to force for the next game. Null = normal odds.
        private CatchKind? devNextCatch;

        private Pawn Pawn => parent as Pawn;

        public int CooldownTicksLeft
        {
            get
            {
                if (fishingCooldownUntilTick <= 0 || Find.TickManager == null)
                {
                    return 0;
                }
                return Mathf.Max(0, fishingCooldownUntilTick - Find.TickManager.TicksGame);
            }
        }

        public bool OnCooldown => CooldownTicksLeft > 0;

        /// <summary>True for the player's own colonists: not guests, prisoners, or quest lodgers.</summary>
        private static bool CanPlay(Pawn pawn) => pawn != null && pawn.IsColonistPlayerControlled && !pawn.IsQuestLodger();

        public static bool IsOnFishingCooldown(Pawn pawn)
        {
            return pawn?.GetComp<CompFishingMinigame>()?.OnCooldown ?? false;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref fishingCooldownUntilTick, "HOF_fishingCooldownUntilTick", 0);
            Scribe_Values.Look(ref notifiedJobId, "HOF_notifiedJobId", -1);
        }

        public override void CompTickInterval(int delta)
        {
            base.CompTickInterval(delta);
            // Runs often for every humanlike pawn, so the cheap checks come first.
            if (!HandsOnFishingMod.Settings.notifyFishingStarted)
            {
                return;
            }
            Pawn pawn = Pawn;
            if (!(pawn?.jobs?.curDriver is JobDriver_Fish driver) || driver.job.loadID == notifiedJobId)
            {
                return;
            }
            // A pawn still walking to the spot can't be waiting for a bite, so skip the slower lookup.
            if (pawn.pather.Moving || !FishingJob.IsWaitingForBite(driver) || !CanPlay(pawn))
            {
                return;
            }
            notifiedJobId = driver.job.loadID;
            // Clicking a message jumps the camera to its target and selects it.
            Messages.Message("HOF_Message_StartedFishing".Translate(pawn.Named("PAWN")), pawn, MessageTypeDefOf.NeutralEvent, historical: false);
        }

        public override string CompInspectStringExtra()
        {
            int left = CooldownTicksLeft;
            if (left <= 0 || Pawn == null || !Pawn.IsColonistPlayerControlled)
            {
                return null;
            }
            return "HOF_CooldownInspect".Translate(left.ToStringTicksToPeriod());
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            Pawn pawn = Pawn;
            if (!CanPlay(pawn))
            {
                yield break;
            }
            if (!(pawn.jobs?.curDriver is JobDriver_Fish driver))
            {
                yield break;
            }
            // Only offer it for a single selected pawn, so a multi-select can't open several games.
            if (Find.Selector.NumSelected != 1)
            {
                yield break;
            }

            var command = new Command_Action
            {
                defaultLabel = "HOF_PlayLabel".Translate(),
                defaultDesc = "HOF_PlayDesc".Translate(),
                icon = HOF_Textures.GizmoIcon,
                action = () => StartMinigame(pawn),
            };

            if (!FishingJob.IsWaitingForBite(driver))
            {
                command.Disable("HOF_NotAtSpot".Translate(pawn.Named("PAWN")));
            }
            else if (OnCooldown)
            {
                // Reachable only if the player orders a cooled-down pawn to fish.
                command.Disable("HOF_OnCooldown".Translate(pawn.Named("PAWN"), CooldownTicksLeft.ToStringTicksToPeriod()));
            }

            yield return command;

            if (Prefs.DevMode)
            {
                yield return DevNextCatchCommand();
            }
        }

        /// <summary>Dev mode only: choose the kind of catch for the next game, for testing.</summary>
        private Command_Action DevNextCatchCommand()
        {
            return new Command_Action
            {
                defaultLabel = "DEV: Next catch: " + (devNextCatch?.ToString() ?? "normal odds"),
                defaultDesc = "Choose what the next minigame catch will be. The mod tries random seeds until "
                    + "the game's own catch roll gives that kind of catch, so winning lands a real catch of that kind.",
                action = () =>
                {
                    var options = new List<FloatMenuOption>
                    {
                        new FloatMenuOption("Normal odds", () => devNextCatch = null),
                    };
                    foreach (CatchKind kind in new[] { CatchKind.Common, CatchKind.Uncommon, CatchKind.Rare, CatchKind.Toxfish, CatchKind.BadOutcome })
                    {
                        options.Add(new FloatMenuOption(kind.ToString(), () => devNextCatch = kind));
                    }
                    Find.WindowStack.Add(new FloatMenu(options));
                },
            };
        }

        private void StartMinigame(Pawn pawn)
        {
            Job job = pawn.CurJob;
            if (job == null)
            {
                return;
            }
            int skill = pawn.skills?.GetSkill(SkillDefOf.Animals)?.Level ?? 0;
            IntVec3 spot = job.GetTarget(TargetIndex.A).Cell;

            // Roll the real catch now, so the window shows what's actually on the line.
            CatchPreview preview = null;
            if (Prefs.DevMode && devNextCatch is CatchKind wanted)
            {
                devNextCatch = null;
                if (!FishingCatch.TryFindSeedFor(pawn, spot, wanted, out catchSeed, out preview))
                {
                    Messages.Message($"DEV: Couldn't roll a {wanted} catch here (this water may not have one, "
                        + "or it's on cooldown). Using normal odds.", pawn, MessageTypeDefOf.RejectInput, historical: false);
                }
            }
            if (preview == null)
            {
                catchSeed = Rand.Int;
                preview = FishingCatch.Preview(pawn, spot, catchSeed);
            }
            Texture2D fishIcon = preview.Icon ?? CommonFishIcon(pawn, spot);

            Find.WindowStack.Add(new Dialog_FishingMinigame(this, pawn, job, skill, preview.Rarity, fishIcon, preview.Label, preview.Kind != CatchKind.Rare));
        }

        /// <summary>Fallback picture: the water's common fish, which is the usual catch.</summary>
        private static Texture2D CommonFishIcon(Pawn pawn, IntVec3 spot)
        {
            WaterBody water = pawn.Map != null && spot.IsValid ? spot.GetWaterBody(pawn.Map) : null;
            if (water != null && water.CommonFish.TryRandomElement(out ThingDef fish) && fish.uiIcon != null)
            {
                return fish.uiIcon;
            }
            return HOF_Textures.GizmoIcon;
        }

        /// <summary>
        /// XP before learning modifiers: the mod settings' amounts, multiplied for the Difficulty
        /// setting. Like the game's own XP, it is then scaled by passion, learning-rate stats,
        /// and the daily learning limit.
        /// </summary>
        public static float CalculateBaseXp(MinigameOutcome outcome, float zoneSeconds)
        {
            var s = HandsOnFishingMod.Settings;
            return XpRules.BaseXp(outcome, zoneSeconds, s.xpPerZoneSecond, s.xpEffortCap, s.xpSuccess)
                * XpRules.DifficultyMultiplier(s.difficulty);
        }

        /// <summary>The XP the pawn will actually gain, after the game's learning modifiers.</summary>
        public static float CalculateXpGain(Pawn pawn, MinigameOutcome outcome, float zoneSeconds)
        {
            SkillRecord skill = pawn?.skills?.GetSkill(SkillDefOf.Animals);
            if (skill == null || skill.TotallyDisabled)
            {
                return 0f;
            }
            return Mathf.Round(CalculateBaseXp(outcome, zoneSeconds) * skill.LearnRateFactor());
        }

        /// <summary>
        /// The skill's progress from a gain, as the result and the finish message show it:
        /// "Animals 1: +142 XP, 7.1% of the level gained", or the level-up line if it crosses a level.
        /// Call it before the XP is learned.
        /// </summary>
        public static string SkillProgressText(SkillRecord skill, float gain, out SkillProgress progress)
        {
            progress = XpRules.Progress(skill.levelInt, skill.xpSinceLastLevel, gain, SkillRecord.XpRequiredToLevelUpFrom);
            return progress.LevelsGained > 0
                ? "HOF_SkillLevelUp".Translate(
                    skill.def.LabelCap.Named("SKILL"),
                    skill.Level.Named("LEVEL"),
                    (skill.Level + progress.LevelsGained).Named("NEWLEVEL"),
                    Mathf.RoundToInt(gain).Named("GAIN"))
                : "HOF_SkillProgress".Translate(
                    skill.def.LabelCap.Named("SKILL"),
                    skill.Level.Named("LEVEL"),
                    Mathf.RoundToInt(gain).Named("GAIN"),
                    (gain / SkillRecord.XpRequiredToLevelUpFrom(skill.levelInt)).ToStringPercent().Named("PERCENT"));
        }

        /// <summary>Called once, when the minigame window closes.</summary>
        public void Notify_MinigameFinished(Pawn pawn, Job job, MinigameOutcome outcome, float playSeconds, float zoneSeconds)
        {
            if (pawn == null || pawn.Destroyed || pawn.Dead || XpRules.WasCancelled(outcome, playSeconds))
            {
                return;
            }
            var s = HandsOnFishingMod.Settings;
            bool landed = outcome == MinigameOutcome.Landed;
            float baseXp = CalculateBaseXp(outcome, zoneSeconds);
            // Worked out before learning, so the daily limit check matches what Learn() applies.
            int bonusXp = Mathf.RoundToInt(CalculateXpGain(pawn, outcome, zoneSeconds));
            // Worked out before learning, so it shows the level the XP was added to.
            SkillRecord skill = pawn.skills?.GetSkill(SkillDefOf.Animals);
            string progress = skill != null && !skill.TotallyDisabled && bonusXp > 0
                ? SkillProgressText(skill, bonusXp, out _)
                : "";

            // Start the cooldown before ending the job, so the pawn doesn't pick fishing straight back up.
            int cooldownTicks = Mathf.RoundToInt(s.cooldownHours * GenDate.TicksPerHour);
            if (cooldownTicks > 0)
            {
                fishingCooldownUntilTick = Find.TickManager.TicksGame + cooldownTicks;
            }

            // End the trip before giving XP: a level-up could change the pawn's fishing stats,
            // and the catch must be rolled with the same stats as the preview.
            EndFishingTrip(pawn, job, landed, catchSeed);

            if (baseXp > 0f)
            {
                pawn.skills?.Learn(SkillDefOf.Animals, baseXp);
            }

            if (landed && s.moodBuff)
            {
                pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(HOF_DefOf.HOF_LandedByHand);
            }

            string key = landed ? "HOF_Message_Landed" : "HOF_Message_Lost";
            Messages.Message(
                ((string)key.Translate(pawn.Named("PAWN"), progress.Named("PROGRESS"))).TrimEnd(),
                pawn,
                landed ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent,
                historical: false);
        }

        /// <summary>
        /// Finish the fishing job. A landed fish moves the job on to its "land the catch"
        /// step, so the game's own code makes the catch; otherwise the job just ends.
        /// </summary>
        private static void EndFishingTrip(Pawn pawn, Job job, bool landed, int seed)
        {
            if (pawn.CurJob != job || !(pawn.jobs?.curDriver is JobDriver_Fish driver))
            {
                return;
            }
            if (landed && FishingJob.IsWaitingForBite(driver))
            {
                FishingCatch.LandCatch(driver, seed);
            }
            if (pawn.CurJob == job)
            {
                pawn.jobs.EndCurrentJob(landed ? JobCondition.Succeeded : JobCondition.Incompletable);
            }
        }
    }
}
