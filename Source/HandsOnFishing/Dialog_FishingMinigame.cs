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
        /// All the window's text, in three sections: how to play (always), the status and
        /// what's hooked (always), then the result once the game is over.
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

            string hooked = HookedText();
            float hookedHeight = Text.CalcHeight(hooked, side.width);
            Widgets.Label(new Rect(side.x, y, side.width, hookedHeight), hooked);
            y += hookedHeight;
            y = DrawDivider(side, y);

            if (game.Outcome != MinigameOutcome.InProgress)
            {
                DrawSection(side, y, "HOF_ResultHeading".Translate(), ResultText());
            }
        }

        /// <summary>A bold heading with its text underneath. Returns the y below it.</summary>
        private static float DrawSection(Rect panel, float y, string heading, string body)
        {
            const float HeadingHeight = 24f;
            Widgets.Label(new Rect(panel.x, y, panel.width, HeadingHeight), "<b>" + heading + "</b>");
            y += HeadingHeight;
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

        private string HookedText()
        {
            if (catchLabel.NullOrEmpty())
            {
                return StyleText();
            }
            // Rare catches are things like corpses or apparel, so don't describe how they "swim".
            string style = catchIsFish ? StyleText() : "";
            return ((string)"HOF_Hooked".Translate(catchLabel.Named("CATCH"), style.Named("STYLE"))).TrimEnd();
        }

        private string ResultText()
        {
            int fishingXp = Mathf.RoundToInt(tripXp);
            int bonusXp = Mathf.RoundToInt(CompFishingMinigame.CalculateXpGain(pawn, game.Outcome, game.ZoneSeconds));
            string detail = "HOF_XpBreakdown".Translate(
                pawn.Named("PAWN"),
                fishingXp.Named("FISHING"),
                bonusXp.Named("BONUS"),
                (fishingXp + bonusXp).Named("TOTAL"));
            SkillRecord skill = pawn.skills?.GetSkill(SkillDefOf.Animals);
            if (skill == null || skill.TotallyDisabled)
            {
                // For example, a trait or backstory that rules out Animals.
                detail += "\n" + "HOF_CantLearn".Translate(pawn.Named("PAWN"));
            }
            else if (CompFishingMinigame.CalculateBaseXp(game.Outcome, game.ZoneSeconds) <= 0f)
            {
                detail += "\n" + "HOF_NoXp".Translate();
            }

            // Explain a small bonus: passion, learning stats, and the daily limit all scale it.
            float learnRate = skill != null && !skill.TotallyDisabled ? skill.LearnRateFactor() : 1f;
            if (learnRate < 0.995f)
            {
                detail += "\n" + "HOF_LearnRate".Translate(pawn.Named("PAWN"), learnRate.ToString("0.##").Named("RATE"));
                if (skill.LearningSaturatedToday)
                {
                    detail += " " + "HOF_LearnRateSaturated".Translate(pawn.Named("PAWN"));
                }
            }

            detail += "\n\n" + (game.Outcome == MinigameOutcome.Landed
                ? (string)"HOF_EndsTripLanded".Translate()
                : (string)"HOF_EndsTripLost".Translate());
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
