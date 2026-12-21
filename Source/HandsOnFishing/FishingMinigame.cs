using System;

namespace HandsOnFishing
{
    public enum FightStyle
    {
        Steady,
        Darter,
        Diver,
    }

    /// <summary>How rare the catch is. Rarer catches fight a little harder.</summary>
    public enum CatchRarity
    {
        Common,
        Uncommon,
        Rare,
    }

    public enum MinigameOutcome
    {
        InProgress,
        Landed,
        Escaped,
        LineSnapped,
        Abandoned,
    }

    /// <summary>
    /// Pure simulation of the minigame, with no drawing and no RimWorld state.
    /// Every position is normalized: 0 is the bottom of the track and 1 is the top.
    ///
    /// The core idea (keep the fish inside a zone you lift against gravity) is a
    /// common genre mechanic. This version adds its own twists:
    ///  - Surges: the fish telegraphs bursts of strength. Reeling while a surging
    ///    fish is inside your zone or climbing builds line tension, and full tension
    ///    snaps the line.
    ///  - Tiring: the longer the fight goes on, the slower the fish moves and the less often it surges.
    ///  - The colonist's Animals skill sets how big the reel zone is.
    ///  - Rarer catches fight a little harder.
    /// </summary>
    public class FishingMinigame
    {
        // Timing
        public const float CountdownSeconds = 3f;
        private const float MaxStep = 0.05f;

        // Reel zone physics (track heights per second, and per second squared)
        private const float Lift = 2.6f;
        private const float Gravity = 2.0f;
        private const float MaxZoneSpeed = 1.2f;
        private const float FloorBounce = 0.35f;

        // Reel zone size, as a fraction of the track, at Animals skill 0 and 20
        private const float ZoneHeightUnskilled = 0.20f;
        private const float ZoneHeightMaster = 0.30f;

        // Fish strength before the Difficulty setting: a base for each rarity, plus or minus a little.
        private const float StrengthCommon = 0.27f;
        private const float StrengthPerRarity = 0.12f;
        private const float StrengthSpread = 0.04f;
        // Strength added per 100% of Difficulty setting above normal (and taken away below it).
        private const float StrengthPerDifficulty = 0.3f;

        // How much the Difficulty setting changes the reel zone: zone size × (1 + this × (1 − setting)).
        // At 50% the zone is 12.5% bigger; at 150% it's 12.5% smaller.
        private const float ZoneSizePerDifficulty = 0.25f;

        // Fish top speed, in track heights per second
        private const float FishBaseSpeed = 0.7f;
        private const float FishSpeedPerStrength = 1.4f;

        // How strongly the fish eases off as it nears its target
        private const float ArriveGain = 3.0f;

        // Fight styles: how fast each can change speed, and the shape of its pattern.
        // Steady: slow, wide sweeps.
        private const float SteadyAccel = 2.4f;
        private const float SteadySpeed = 0.35f;
        // Darter: fast, short dashes with holds between them.
        private const float DarterAccel = 7.0f;
        private const float DarterSpeed = 1.6f;
        private const float DarterDashMin = 0.15f;
        private const float DarterDashMax = 0.35f;
        private const float DarterHoldMin = 0.2f;
        private const float DarterHoldMax = 0.5f;
        // Diver: wobbles in a low band, sometimes bolting up.
        private const float DiverAccel = 4.0f;
        private const float DiverSpeed = 1f;
        private const float DiverLowMin = 0.15f;
        private const float DiverLowMax = 0.4f;
        private const float DiverClimbChance = 0.15f;
        private const float FishMin = 0.02f;
        private const float FishMax = 0.98f;

        // Catch meter
        private const float StartProgress = 0.35f;
        private const float FillRate = 0.2f;
        private const float BaseDrainRate = 0.115f;

        // Surges and tension
        private const float SurgeWarningSeconds = 0.75f;
        private const float TensionGainPerSecond = 1.3f;
        private const float TensionDecaySurging = 0.3f;
        private const float TensionDecayCalm = 0.25f;
        private const float SurgeSpeedFactor = 1.8f;

        // Tiring: over this many seconds of play, the fish loses up to this share of its speed.
        private const float TireSeconds = 40f;
        private const float MaxTiring = 0.5f;

        // Above 100% difficulty, per 100% of setting: the share of the catch bar's fill rate taken
        // away, and the share of the fish's tiring taken away.
        private const float FillCutPerDifficulty = 0.2f;
        private const float TiringCutPerDifficulty = 0.6f;

        private readonly Random rng;

        public readonly FightStyle Style;
        public readonly float Strength;
        public readonly float ZoneHeight;

        // Set by the Difficulty setting above 100%: the catch bar's fill rate, and how much the fish can tire.
        private readonly float fillRate;
        private readonly float maxTiring;

        public float ZonePos { get; private set; }
        public float FishPos { get; private set; } = 0.5f;
        public float Progress { get; private set; } = StartProgress;
        public float Tension { get; private set; }
        public float Elapsed { get; private set; }
        /// <summary>Seconds of play with the fish inside the reel zone. Rewards effort, win or lose.</summary>
        public float ZoneSeconds { get; private set; }
        public bool FishInZone { get; private set; }
        public bool SurgeWarning { get; private set; }
        public bool Surging { get; private set; }
        public MinigameOutcome Outcome { get; private set; } = MinigameOutcome.InProgress;

        /// <summary>False until the player presses Start. Nothing moves before then.</summary>
        public bool Started { get; private set; }
        public bool CountingDown => Started && Elapsed < CountdownSeconds;
        /// <summary>Whole seconds left in the countdown, for display.</summary>
        public int CountdownLeft => (int)Math.Ceiling(CountdownSeconds - Elapsed);
        public float PlaySeconds => Math.Max(0f, Elapsed - CountdownSeconds);

        /// <summary>How tired the fish is, from 0 at the start of play to 1 after <see cref="TireSeconds"/>.</summary>
        public float Tiredness => Math.Min(1f, PlaySeconds / TireSeconds);
        public float ZoneTop => ZonePos + ZoneHeight;

        private float zoneVel;
        private float fishVel;
        private float fishTarget = 0.5f;
        private float retargetTimer;
        private float surgeTimer;
        private float surgeRemaining;
        // A Darter holding still between dashes, and a Diver on its way up.
        private bool holding;
        private bool climbing;

        /// <param name="skillLevel">The colonist's Animals skill, 0 to 20.</param>
        /// <param name="rarity">How rare the hooked catch is.</param>
        /// <param name="difficultyMultiplier">From mod settings. 1 is normal.</param>
        /// <param name="rng">Source of randomness. Pass a seeded one for repeatable games.</param>
        public FishingMinigame(int skillLevel, CatchRarity rarity, float difficultyMultiplier, Random rng)
        {
            this.rng = rng ?? new Random();
            float skill = Clamp01(skillLevel / 20f);
            float zoneScale = 1f + ZoneSizePerDifficulty * (1f - difficultyMultiplier);
            ZoneHeight = Lerp(ZoneHeightUnskilled, ZoneHeightMaster, skill) * zoneScale;
            Style = (FightStyle)this.rng.Next(3);
            float strength = StrengthCommon + StrengthPerRarity * (int)rarity + RandRange(-StrengthSpread, StrengthSpread);
            // The setting shifts strength by a fixed amount rather than scaling it, so it matters
            // as much for a weak common fish as for a strong rare one.
            Strength = Clamp01(strength + StrengthPerDifficulty * (difficultyMultiplier - 1f));
            // Above 100% the setting also fills the catch bar more slowly and lets the fish tire less,
            // so the top of the range stays hard for players who have mastered the rest.
            float aboveNormal = Math.Max(0f, difficultyMultiplier - 1f);
            fillRate = FillRate * (1f - FillCutPerDifficulty * aboveNormal);
            maxTiring = MaxTiring * (1f - TiringCutPerDifficulty * aboveNormal);
            // Start the reel zone centered on the fish, which starts mid-track.
            ZonePos = 0.5f - ZoneHeight / 2f;
            FishInZone = true;
            surgeTimer = NextSurgeDelay();
        }

        /// <summary>Starts the countdown. Until then, <see cref="Step"/> does nothing.</summary>
        public void Start()
        {
            Started = true;
        }

        /// <summary>Advance the simulation.</summary>
        /// <param name="dt">Real seconds since the last step.</param>
        /// <param name="reeling">True while the player holds the reel input.</param>
        public void Step(float dt, bool reeling)
        {
            if (!Started || Outcome != MinigameOutcome.InProgress || dt <= 0f)
            {
                return;
            }
            // Break long frames into small steps so a hitch can't teleport anything.
            while (dt > 0f && Outcome == MinigameOutcome.InProgress)
            {
                float step = Math.Min(dt, MaxStep);
                StepInternal(step, reeling);
                dt -= step;
            }
        }

        public void Abandon()
        {
            if (Outcome == MinigameOutcome.InProgress)
            {
                Outcome = MinigameOutcome.Abandoned;
            }
        }

        private void StepInternal(float dt, bool reeling)
        {
            Elapsed += dt;

            // The zone stays centered during the countdown, so the game starts with the fish inside it.
            if (CountingDown)
            {
                return;
            }
            StepZone(dt, reeling);

            StepSurge(dt);
            StepFish(dt);

            FishInZone = FishPos >= ZonePos && FishPos <= ZoneTop;
            if (FishInZone)
            {
                ZoneSeconds += dt;
            }

            float drain = BaseDrainRate + 0.12f * Strength;
            Progress = Clamp01(Progress + (FishInZone ? fillRate : -drain) * dt);

            // Reeling against a surging fish strains the line: while it's in your zone, or
            // while it climbs, since chasing a climbing fish means reeling hard after it.
            if (Surging && reeling && (FishInZone || fishVel > 0f))
            {
                Tension = Clamp01(Tension + TensionGainPerSecond * dt);
            }
            else
            {
                Tension = Clamp01(Tension - (Surging ? TensionDecaySurging : TensionDecayCalm) * dt);
            }

            if (Tension >= 1f)
            {
                Outcome = MinigameOutcome.LineSnapped;
            }
            else if (Progress >= 1f)
            {
                Outcome = MinigameOutcome.Landed;
            }
            else if (Progress <= 0f)
            {
                Outcome = MinigameOutcome.Escaped;
            }
        }

        private void StepZone(float dt, bool reeling)
        {
            zoneVel += (reeling ? Lift : -Gravity) * dt;
            zoneVel = Math.Clamp(zoneVel, -MaxZoneSpeed, MaxZoneSpeed);
            ZonePos += zoneVel * dt;

            if (ZonePos < 0f)
            {
                ZonePos = 0f;
                zoneVel = zoneVel < -0.2f ? -zoneVel * FloorBounce : 0f;
            }
            float maxPos = 1f - ZoneHeight;
            if (ZonePos > maxPos)
            {
                ZonePos = maxPos;
                if (zoneVel > 0f)
                {
                    zoneVel = 0f;
                }
            }
        }

        private void StepSurge(float dt)
        {
            if (Surging)
            {
                surgeRemaining -= dt;
                if (surgeRemaining <= 0f)
                {
                    Surging = false;
                    surgeTimer = NextSurgeDelay();
                }
                return;
            }

            surgeTimer -= dt;
            SurgeWarning = surgeTimer <= SurgeWarningSeconds && surgeTimer > 0f;
            if (surgeTimer <= 0f)
            {
                SurgeWarning = false;
                Surging = true;
                surgeRemaining = RandRange(1.0f, 1.6f);
                // A surge is a burst of strength, so the fish heads somewhere new.
                PickTarget(forceBig: true);
            }
        }

        private void StepFish(float dt)
        {
            retargetTimer -= dt;
            // Pick the next spot shortly before arriving, so the fish keeps swimming instead of stopping dead.
            // A holding Darter, and a Diver wobbling near the bottom, stay put until their timer ends.
            bool waitsForTimer = holding || (Style == FightStyle.Diver && !climbing);
            if (retargetTimer <= 0f || (!waitsForTimer && Math.Abs(FishPos - fishTarget) < 0.06f))
            {
                PickTarget(forceBig: false);
            }

            float energy = 1f - maxTiring * Tiredness;
            float maxSpeed = (FishBaseSpeed + FishSpeedPerStrength * Strength) * StyleSpeed() * energy * (Surging ? SurgeSpeedFactor : 1f);

            // The fish can only change speed so quickly. This cap is what keeps
            // its motion smooth: it speeds up, cruises and slows down like a swimmer.
            float maxAccel;
            switch (Style)
            {
                case FightStyle.Darter: maxAccel = DarterAccel; break;
                case FightStyle.Diver: maxAccel = DiverAccel; break;
                default: maxAccel = SteadyAccel; break;
            }
            if (Surging)
            {
                maxAccel *= SurgeSpeedFactor;
            }

            // Head toward the target, easing off as it gets close.
            // A tired fish slows down everywhere, not just at top speed, so the player can see it.
            float desiredVel = Math.Clamp((fishTarget - FishPos) * ArriveGain * energy, -maxSpeed, maxSpeed);
            fishVel = MoveTowards(fishVel, desiredVel, maxAccel * dt);

            float next = FishPos + fishVel * dt;
            if (next < FishMin || next > FishMax)
            {
                next = Math.Clamp(next, FishMin, FishMax);
                fishVel = 0f;
            }
            FishPos = next;
        }

        private float StyleSpeed()
        {
            switch (Style)
            {
                case FightStyle.Darter: return DarterSpeed;
                case FightStyle.Diver: return DiverSpeed;
                default: return SteadySpeed;
            }
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta)
            {
                return target;
            }
            return current + Math.Sign(target - current) * maxDelta;
        }

        /// <summary>
        /// Where the fish swims next. Each style has its own clear pattern, so players can
        /// learn to read it:
        ///  - Steady: long, smooth sweeps from one end of the track to the other, never stopping.
        ///  - Darter: a quick dash, then it holds still for a moment, then another dash.
        ///  - Diver: hugs the bottom with small wobbles, then bolts up and plunges straight back.
        /// A surge (forceBig) is each style's burst: Steady turns around, Darter makes a long run, and Diver bolts up.
        /// </summary>
        private void PickTarget(bool forceBig)
        {
            float target;
            switch (Style)
            {
                case FightStyle.Darter:
                    if (!holding && !forceBig)
                    {
                        // Just arrived: hold still.
                        holding = true;
                        target = FishPos;
                        retargetTimer = RandRange(DarterHoldMin, DarterHoldMax);
                    }
                    else
                    {
                        holding = false;
                        // A surge sends it on a long run instead of a short dash.
                        float dash = (forceBig ? RandRange(0.4f, 0.65f) : RandRange(DarterDashMin, DarterDashMax)) * (rng.NextDouble() < 0.5 ? -1f : 1f);
                        target = FishPos + dash;
                        if (target < 0.06f || target > 0.94f)
                        {
                            target = FishPos - dash;
                        }
                        retargetTimer = 2f;
                    }
                    break;

                case FightStyle.Diver:
                    if (forceBig || (!climbing && rng.NextDouble() < DiverClimbChance))
                    {
                        // Bolt up toward the surface. Once it gets there, the next pick plunges back.
                        climbing = true;
                        target = RandRange(0.6f, 0.9f);
                        retargetTimer = 2.5f;
                    }
                    else
                    {
                        climbing = false;
                        target = RandRange(DiverLowMin, DiverLowMax);
                        retargetTimer = RandRange(0.6f, 1.2f);
                    }
                    break;

                default:
                    // Sweep to the other half of the track. A surge turns it around mid-sweep.
                    bool up = forceBig && fishVel != 0f ? fishVel < 0f : FishPos < 0.5f;
                    target = up ? RandRange(0.62f, 0.92f) : RandRange(0.08f, 0.38f);
                    retargetTimer = 4f;
                    break;
            }
            fishTarget = Math.Clamp(target, 0.03f, 0.97f);
        }

        private float NextSurgeDelay()
        {
            // Stronger fish surge more often, and tired ones less often: up to twice as far apart at
            // 100% difficulty and below, less above it, where the fish tires less.
            return RandRange(3.0f, 6.0f) * (1.2f - 0.5f * Strength) * (1f + Tiredness * maxTiring / MaxTiring);
        }

        private float RandRange(float min, float max) => min + (float)rng.NextDouble() * (max - min);

        private static float Clamp01(float v) => Math.Clamp(v, 0f, 1f);

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
