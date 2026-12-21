using System;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace HandsOnFishing
{
    /// <summary>
    /// The minigame window. It pauses the game, runs the simulation in real time,
    /// and pays out through the comp when it closes.
    /// </summary>
    public class Dialog_FishingMinigame : Window
    {
        private static readonly Color WaterTop = new Color(0.16f, 0.36f, 0.52f);
        private static readonly Color WaterBottom = new Color(0.05f, 0.12f, 0.22f);
        private static readonly Color ZoneCalm = new Color(0.45f, 0.85f, 0.45f, 0.45f);
        private static readonly Color ZoneStrained = new Color(0.95f, 0.3f, 0.25f, 0.6f);
        // The bar column sits on a lighter panel than the text column, and each meter sits
        // in a dark channel a little larger than the meter itself.
        private static readonly Color BarPanelBack = new Color(0.184f, 0.196f, 0.216f);
        private static readonly Color MeterChannel = new Color(0.082f, 0.094f, 0.114f);
        private static readonly Color MeterFill = new Color(0.35f, 0.8f, 0.35f);
        private static readonly Color TensionFill = new Color(0.9f, 0.35f, 0.2f);
        private static readonly Color SurgeColor = new Color(1f, 0.65f, 0.15f);
        private static readonly Color LandedColor = new Color(0.45f, 0.9f, 0.45f);
        private static readonly Color LostColor = new Color(0.95f, 0.45f, 0.4f);

        private const float TrackWidth = 90f;
        private const float MeterWidth = 14f;
        // How far the dark channel reaches past the meter on every side.
        private const float ChannelPad = 4f;
        private const float ChannelWidth = MeterWidth + 2f * ChannelPad;
        // Space between the edge of the bar panel and what's drawn on it.
        private const float BarPanelPad = 10f;
        // Space between the bar panel and the text column.
        private const float ColumnGap = 20f;
        private const float FishSize = 40f;
        // The water bar's orange outline during a surge and its warning.
        private const int SurgeOutlineWidth = 3;
        private const float WarningPulseSeconds = 0.375f;
        // The result's Animals skill bar.
        private const float SkillBarGap = 10f;
        private const float SkillBarHeight = 10f;
        private const float SkillBarFramePad = 4f;
        private const float SectionHeadingHeight = 24f;
        // Two grays: the progress the colonist already had, then this minigame's bonus, brighter.
        private static readonly Color SkillBarEarlier = new Color(0.42f, 0.44f, 0.47f);
        private static readonly Color SkillBarGain = new Color(0.85f, 0.86f, 0.88f);
        private const int WaterBands = 24;
        private const float SectionGap = 20f;
        // The same gap between the water and each channel, clearly wider than a channel,
        // so the bars and the gaps between them don't read as a striped pattern.
        private const float MeterGap = 26f;
        private const float MeterLabelWidth = 56f;
        private const float MeterLabelHeight = 20f;
        private const float BottomBarHeight = 40f;
        private const float ButtonWidth = 120f;
        private const float ButtonHeight = 40f;
        private const float MaxFrameSeconds = 0.1f;

        private readonly CompFishingMinigame comp;
        private readonly Pawn pawn;
        private readonly Job job;
        private readonly Texture2D fishIcon;
        private readonly string catchLabel;
        private readonly bool catchIsFish;
        private readonly FishingMinigame game;
        private readonly TimeSpeed timeSpeedOnOpen;

        // XP the trip had already taught when the window opened. The game is paused while
        // the window is open, so this doesn't change.
        private readonly float tripXp;

        private bool rewardsGiven;
        private double lastFrameTime = -1d;

        public override Vector2 InitialSize => new Vector2(620f, 662f);

        public Dialog_FishingMinigame(CompFishingMinigame comp, Pawn pawn, Job job, int skillLevel, CatchRarity rarity, Texture2D fishIcon, string catchLabel, bool catchIsFish)
        {
            this.catchIsFish = catchIsFish;
            this.comp = comp;
            this.pawn = pawn;
            this.job = job;
            this.fishIcon = fishIcon;
            this.catchLabel = catchLabel;
            game = new FishingMinigame(skillLevel, rarity, HandsOnFishingMod.Settings.difficulty, new System.Random());
            tripXp = FishingJob.XpGainedSoFar(pawn);
            timeSpeedOnOpen = Find.TickManager.CurTimeSpeed;

            forcePause = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            closeOnAccept = false;
            closeOnCancel = true;
            doCloseX = false;
            preventCameraMotion = true;
        }

        /// <summary>
        /// Advance the game once per drawn frame, timed with the real clock, so the
        /// motion on screen always matches the time that passed between frames.
        /// </summary>
        private void AdvanceSimulation()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (lastFrameTime < 0d)
            {
                lastFrameTime = now;
                return;
            }
            // Cap long hitches so a stutter can't make the fish escape unseen.
            float dt = Mathf.Min((float)(now - lastFrameTime), MaxFrameSeconds);
            lastFrameTime = now;

            if (game.Outcome != MinigameOutcome.InProgress)
            {
                return;
            }
            game.Step(dt, ReelControls.Held());
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (Event.current.type == EventType.Repaint)
            {
                AdvanceSimulation();
            }

            // Swallow the reel keys so RimWorld doesn't act on them too, and always Space,
            // RimWorld's pause key, so it can't toggle pause behind the window.
            if (Event.current.type == EventType.KeyDown)
            {
                KeyCode key = Event.current.keyCode;
                var s = HandsOnFishingMod.Settings;
                if (key == KeyCode.Space || key == s.reelKey1 || key == s.reelKey2)
                {
                    Event.current.Use();
                }
            }

            float top = inRect.y;
            float columnHeight = inRect.yMax - BottomBarHeight - 10f - top;
            float barPanelWidth = BarPanelPad + TrackWidth + 2f * (MeterGap + ChannelWidth) + BarPanelPad;
            Rect barPanel = new Rect(inRect.x, top, barPanelWidth, columnHeight);
            float innerTop = barPanel.y + BarPanelPad;
            float meterHeight = barPanel.yMax - BarPanelPad - MeterLabelHeight - innerTop;
            Rect track = new Rect(barPanel.x + BarPanelPad, innerTop, TrackWidth, meterHeight);
            Rect catchChannel = new Rect(track.xMax + MeterGap, innerTop, ChannelWidth, meterHeight);
            Rect tensionChannel = new Rect(catchChannel.xMax + MeterGap, innerTop, ChannelWidth, meterHeight);
            Rect side = new Rect(barPanel.xMax + ColumnGap, top, inRect.xMax - barPanel.xMax - ColumnGap, columnHeight);

            Widgets.DrawBoxSolid(barPanel, BarPanelBack);
            DrawTrack(track);
            DrawMeter(catchChannel, game.Progress, MeterFill, "HOF_Catch".Translate());
            DrawMeter(tensionChannel, game.Tension, TensionFill, "HOF_Tension".Translate());
            DrawInfoPanel(side);
            DrawBottomBar(new Rect(inRect.x, inRect.yMax - BottomBarHeight, inRect.width, BottomBarHeight));
        }

        private string StatusText()
        {
            switch (game.Outcome)
            {
                case MinigameOutcome.Landed: return "HOF_Result_Landed".Translate();
                case MinigameOutcome.LineSnapped: return "HOF_Result_LineSnapped".Translate();
                case MinigameOutcome.Escaped:
                case MinigameOutcome.Abandoned: return "HOF_Result_Escaped".Translate();
            }
            if (!game.Started)
            {
                return "HOF_Title".Translate();
            }
            if (game.CountingDown)
            {
                return "HOF_Countdown".Translate(game.CountdownLeft);
            }
            if (game.Surging)
            {
                return "HOF_Surge".Translate();
            }
            if (game.SurgeWarning)
            {
                return "HOF_SurgeWarning".Translate();
            }
            return "HOF_Title".Translate();
        }

        private Color StatusColor()
        {
            switch (game.Outcome)
            {
                case MinigameOutcome.Landed: return LandedColor;
                case MinigameOutcome.InProgress: return game.Surging || game.SurgeWarning ? SurgeColor : Color.white;
                default: return LostColor;
            }
        }

        private string StyleText()
        {
            switch (game.Style)
            {
                case FightStyle.Darter: return "HOF_Style_Darter".Translate();
                case FightStyle.Diver: return "HOF_Style_Diver".Translate();
                default: return "HOF_Style_Steady".Translate();
            }
        }

        private void DrawTrack(Rect track)
        {
            // Water gradient, drawn as horizontal bands
            float bandH = track.height / WaterBands;
            for (int i = 0; i < WaterBands; i++)
            {
                Color c = Color.Lerp(WaterTop, WaterBottom, i / (float)(WaterBands - 1));
                Widgets.DrawBoxSolid(new Rect(track.x, track.y + i * bandH, track.width, bandH + 1f), c);
            }

            // Reel zone: shifts from green to red as line tension rises
            float zoneY = YFor(track, game.ZoneTop);
            Rect zone = new Rect(track.x + 4f, zoneY, track.width - 8f, game.ZoneHeight * track.height);
            Widgets.DrawBoxSolid(zone, Color.Lerp(ZoneCalm, ZoneStrained, game.Tension));
            GUI.color = game.FishInZone ? Color.white : new Color(1f, 1f, 1f, 0.5f);
            Widgets.DrawBox(zone, 2);
            GUI.color = Color.white;

            // Fish: orange with a "!" during a surge (only while the game is running)
            bool running = game.Outcome == MinigameOutcome.InProgress;
            bool surging = running && game.Surging;
            float fishCenterY = YFor(track, game.FishPos);
            Rect fishRect = new Rect(track.center.x - FishSize / 2f, fishCenterY - FishSize / 2f, FishSize, FishSize);
            if (surging)
            {
                GUI.color = SurgeColor;
            }
            Widgets.DrawTextureFitted(fishRect, fishIcon, 1f);
            GUI.color = Color.white;

            if (surging)
            {
                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = SurgeColor;
                Widgets.Label(new Rect(fishRect.xMax - 4f, fishRect.y, 30f, FishSize), "!");
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
                Text.Font = GameFont.Small;
            }

            DrawTrackOutline(track, surging, running && game.SurgeWarning);
        }

        /// <summary>
        /// The water bar's outline, which shows surges where the player is already looking:
        /// faint white normally, pulsing orange during the warning, solid orange during the surge.
        /// It's drawn just outside the water so it never hides the fish.
        /// </summary>
        private void DrawTrackOutline(Rect track, bool surging, bool warning)
        {
            if (surging)
            {
                GUI.color = SurgeColor;
                Widgets.DrawBox(track.ExpandedBy(SurgeOutlineWidth), SurgeOutlineWidth);
            }
            else if (warning)
            {
                // A smooth pulse, slow enough to notice: about two in the 0.75-second warning.
                float pulse = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * game.Elapsed / WarningPulseSeconds);
                GUI.color = new Color(SurgeColor.r, SurgeColor.g, SurgeColor.b, Mathf.Lerp(0.15f, 1f, pulse));
                Widgets.DrawBox(track.ExpandedBy(SurgeOutlineWidth), SurgeOutlineWidth);
            }
            else
            {
                GUI.color = new Color(1f, 1f, 1f, 0.4f);
                Widgets.DrawBox(track, 1);
            }
            GUI.color = Color.white;
        }

        /// <summary>
        /// A vertical meter that fills from the bottom, sitting in a dark channel a little
        /// larger than itself, with its name underneath.
        /// </summary>
        private static void DrawMeter(Rect channel, float fraction, Color fill, string label)
        {
            Widgets.DrawBoxSolid(channel, MeterChannel);
            Rect meter = channel.ContractedBy(ChannelPad);
            // A faint tint of the meter's own color where it's empty, so the two meters are
            // easy to tell apart even before they start to fill.
            Widgets.DrawBoxSolid(meter, new Color(fill.r, fill.g, fill.b, 0.12f));
            float fillH = meter.height * Mathf.Clamp01(fraction);
            Widgets.DrawBoxSolid(new Rect(meter.x, meter.yMax - fillH, meter.width, fillH), fill);
            TooltipHandler.TipRegion(channel, label);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperCenter;
            Widgets.Label(new Rect(channel.center.x - MeterLabelWidth / 2f, channel.yMax + 2f, MeterLabelWidth, MeterLabelHeight), label);
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
        }

        /// <summary>
        /// All the window's text: how to play and the status with what's hooked (always), then,
        /// once the game is over, the result and what closing the window does.
        /// </summary>
        private void DrawInfoPanel(Rect side)
        {
            var s = HandsOnFishingMod.Settings;
            string howToPlay = "HOF_HowToPlay".Translate(
                ReelControls.Label(s.reelKey1).Named("KEY1"),
                ReelControls.Label(s.reelKey2).Named("KEY2"));
            float y = DrawSection(side, side.y, "HOF_HowToPlayHeading".Translate(), howToPlay);
            y = DrawDivider(side, y);

            // Status: big and colored, with room for its longest message so the text below doesn't jump.
            Text.Font = GameFont.Medium;
            float statusHeight = StatusHeight(side.width);
            GUI.color = StatusColor();
            Widgets.Label(new Rect(side.x, y, side.width, statusHeight), StatusText());
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            y += statusHeight + 4f;

            // The fight style is for the player to discover once play begins, so keep it hidden
            // before Start and during the countdown. Dev mode shows it early, for testing.
            string hooked = HookedText(Prefs.DevMode || (game.Started && !game.CountingDown));
            // Room for the line with the style, so the text below doesn't jump when it appears.
            float hookedHeight = Text.CalcHeight(HookedText(true), side.width);
            Widgets.Label(new Rect(side.x, y, side.width, hookedHeight), hooked);
            y += hookedHeight;
            y = DrawDivider(side, y);

            if (game.Outcome != MinigameOutcome.InProgress)
            {
                y = DrawResult(side, y);

                // What closing the window does, always at the bottom, unless the result reaches it.
                string next = NextText();
                float nextHeight = Text.CalcHeight(next, side.width);
                y = Mathf.Max(y, side.yMax - nextHeight - SectionGap);
                y = DrawDivider(side, y);
                // No heading: sitting just above the Done button says enough.
                Widgets.Label(new Rect(side.x, y, side.width, nextHeight), next);
            }
        }

        /// <summary>
        /// The Animals skill's progress toward its next level, with this minigame's bonus shown
        /// as a brighter piece at the end, so a small number of XP still looks like progress.
        /// The bonus is only given when the window closes, so this shows what it will add.
        /// Returns the y below it.
        /// </summary>
        private float DrawSkillBar(Rect panel, float y)
        {
            SkillRecord skill = pawn.skills?.GetSkill(SkillDefOf.Animals);
            float gain = CompFishingMinigame.CalculateXpGain(pawn, game.Outcome, game.ZoneSeconds);
            if (skill == null || skill.TotallyDisabled || gain <= 0f)
            {
                return y;
            }

            string label = CompFishingMinigame.SkillProgressText(skill, gain, out SkillProgress progress);
            float labelHeight = Text.CalcHeight(label, panel.width);
            Widgets.Label(new Rect(panel.x, y, panel.width, labelHeight), label);

            // The Catch and Tension meters' look, lying on its side: a dark channel on the bar
            // column's gray, so it shows against the window. Two tones: the progress the colonist
            // already had, then this minigame's bonus, brighter.
            Rect frame = new Rect(panel.x, y + labelHeight + 4f, panel.width, SkillBarHeight + 2f * (ChannelPad + SkillBarFramePad));
            Widgets.DrawBoxSolid(frame, BarPanelBack);
            Rect channel = frame.ContractedBy(SkillBarFramePad);
            Widgets.DrawBoxSolid(channel, MeterChannel);
            Rect bar = channel.ContractedBy(ChannelPad);
            Widgets.DrawBoxSolid(new Rect(bar.x, bar.y, bar.width * progress.StartFraction, bar.height), SkillBarEarlier);
            float gainX = bar.x + bar.width * progress.StartFraction;
            Widgets.DrawBoxSolid(new Rect(gainX, bar.y, bar.width * (progress.EndFraction - progress.StartFraction), bar.height), SkillBarGain);
            return frame.yMax + SkillBarGap;
        }

        /// <summary>A bold heading with its text underneath. Returns the y below it.</summary>
        private static float DrawSection(Rect panel, float y, string heading, string body)
        {
            Widgets.Label(new Rect(panel.x, y, panel.width, SectionHeadingHeight), "<b>" + heading + "</b>");
            y += SectionHeadingHeight;
            float bodyHeight = Text.CalcHeight(body, panel.width);
            Widgets.Label(new Rect(panel.x, y, panel.width, bodyHeight), body);
            return y + bodyHeight;
        }

        private static float DrawDivider(Rect panel, float y)
        {
            y += SectionGap / 2f;
            GUI.color = new Color(1f, 1f, 1f, 0.25f);
            Widgets.DrawLineHorizontal(panel.x, y, panel.width);
            GUI.color = Color.white;
            return y + SectionGap / 2f;
        }

        /// <summary>Height for the tallest status message, in the current font.</summary>
        private static float StatusHeight(float width)
        {
            float h = 0f;
            foreach (string key in new[] { "HOF_Title", "HOF_SurgeWarning", "HOF_Surge", "HOF_Result_Landed", "HOF_Result_LineSnapped", "HOF_Result_Escaped" })
            {
                h = Mathf.Max(h, Text.CalcHeight(key.Translate(), width));
            }
            return h;
        }

        /// <summary>What's hooked, and how it fights if showStyle is true.</summary>
        private string HookedText(bool showStyle)
        {
            if (catchLabel.NullOrEmpty())
            {
                return showStyle ? StyleText() : "";
            }
            // Rare catches are things like corpses or apparel, so don't describe how they "swim".
            string style = catchIsFish && showStyle ? StyleText() : "";
            return ((string)"HOF_Hooked".Translate(catchLabel.Named("CATCH"), style.Named("STYLE"))).TrimEnd();
        }

        /// <summary>
        /// The result: the skill line and bar first, then one line with where the XP came from
        /// and any multipliers. Hovering that line explains the learning rate. Returns the y below it.
        /// </summary>
        private float DrawResult(Rect panel, float y)
        {
            Widgets.Label(new Rect(panel.x, y, panel.width, SectionHeadingHeight), "<b>" + "HOF_ResultHeading".Translate() + "</b>");
            y += SectionHeadingHeight;
            y = DrawSkillBar(panel, y);

            string detail = ResultText(out string tip);
            float height = Text.CalcHeight(detail, panel.width);
            Rect rect = new Rect(panel.x, y, panel.width, height);
            if (!tip.NullOrEmpty())
            {
                Widgets.DrawHighlightIfMouseover(rect);
                TooltipHandler.TipRegion(rect, tip);
            }
            Widgets.Label(rect, detail);
            return y + height;
        }

        /// <summary>The line under the skill bar, and the tooltip that explains it, if any.</summary>
        private string ResultText(out string tip)
        {
            tip = null;
            SkillRecord skill = pawn.skills?.GetSkill(SkillDefOf.Animals);
            if (skill == null || skill.TotallyDisabled)
            {
                // For example, a trait or backstory that rules out Animals.
                return "HOF_CantLearn".Translate(pawn.Named("PAWN"));
            }

            int fishingXp = Mathf.RoundToInt(tripXp);
            int bonusXp = Mathf.RoundToInt(CompFishingMinigame.CalculateXpGain(pawn, game.Outcome, game.ZoneSeconds));
            string detail = "HOF_XpBreakdown".Translate(fishingXp.Named("FISHING"), bonusXp.Named("BONUS"));
            if (CompFishingMinigame.CalculateBaseXp(game.Outcome, game.ZoneSeconds) <= 0f)
            {
                return detail + " " + "HOF_NoXp".Translate();
            }

            // Only the multipliers that changed the bonus, so a normal result stays short.
            var multipliers = new System.Collections.Generic.List<string>();
            float difficultyXp = XpRules.DifficultyMultiplier(HandsOnFishingMod.Settings.difficulty);
            if (Mathf.Abs(difficultyXp - 1f) > 0.001f)
            {
                multipliers.Add("HOF_DifficultyXp".Translate(difficultyXp.ToString("0.##").Named("MULTIPLIER")));
            }
            float learnRate = skill.LearnRateFactor();
            if (learnRate < 0.995f)
            {
                multipliers.Add("HOF_LearnRate".Translate(learnRate.ToString("0.##").Named("RATE")));
                tip = "HOF_LearnRateTip".Translate();
                if (skill.LearningSaturatedToday)
                {
                    tip += "\n\n" + "HOF_LearnRateSaturated".Translate(pawn.Named("PAWN"));
                }
            }
            if (multipliers.Count > 0)
            {
                detail += " " + "HOF_BonusMultipliers".Translate(string.Join(", ", multipliers));
            }
            return detail;
        }

        /// <summary>What closing the window does: lands the catch, ends the trip, and the rest.</summary>
        private string NextText()
        {
            string detail = game.Outcome == MinigameOutcome.Landed
                ? (string)"HOF_EndsTripLanded".Translate()
                : (string)"HOF_EndsTripLost".Translate();
            float hours = HandsOnFishingMod.Settings.cooldownHours;
            if (hours > 0f)
            {
                detail += " " + "HOF_CooldownNotice".Translate(pawn.Named("PAWN"), hours.ToString("0.#").Named("HOURS"));
            }
            return detail;
        }

        private void DrawBottomBar(Rect bar)
        {
            Rect button = new Rect(bar.xMax - ButtonWidth, bar.yMax - ButtonHeight, ButtonWidth, ButtonHeight);
            if (!game.Started)
            {
                // Before the game starts, take as long as you like to read the window.
                if (Widgets.ButtonText(button, "HOF_Start".Translate()))
                {
                    game.Start();
                }
                Rect cancel = new Rect(button.x - ButtonWidth - 10f, button.y, ButtonWidth, ButtonHeight);
                if (Widgets.ButtonText(cancel, "HOF_Cancel".Translate()))
                {
                    Close();
                }
                return;
            }
            bool finished = game.Outcome != MinigameOutcome.InProgress;
            if (Widgets.ButtonText(button, finished ? "HOF_Done".Translate() : "HOF_GiveUp".Translate()))
            {
                Close();
            }
        }

        private static float YFor(Rect track, float normalized)
        {
            return track.yMax - normalized * track.height;
        }

        public override void PreClose()
        {
            base.PreClose();
            game.Abandon();
            GiveRewardsOnce();
        }

        public override void PostClose()
        {
            base.PostClose();
            // Put the game speed back to what it was, in case a key press changed it while we were open.
            Find.TickManager.CurTimeSpeed = timeSpeedOnOpen;
        }

        private void GiveRewardsOnce()
        {
            if (rewardsGiven)
            {
                return;
            }
            rewardsGiven = true;
            try
            {
                comp.Notify_MinigameFinished(pawn, job, game.Outcome, game.PlaySeconds, game.ZoneSeconds);
            }
            catch (Exception e)
            {
                Log.Error($"[Hands-On Fishing] Error giving minigame rewards: {e}");
            }
        }
    }
}
