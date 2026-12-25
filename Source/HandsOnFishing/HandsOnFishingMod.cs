using UnityEngine;
using Verse;

namespace HandsOnFishing
{
    public class HandsOnFishingSettings : ModSettings
    {
        public const float DefaultXpPerZoneSecond = 15f;
        public const float DefaultXpEffortCap = 300f;
        public const float DefaultXpSuccess = 500f;
        public const float DefaultDifficulty = 1f;
        public const float MaxDifficulty = 2f;
        public const float DefaultCooldownHours = 6f;
        public const KeyCode DefaultReelKey1 = KeyCode.Mouse0;
        public const KeyCode DefaultReelKey2 = KeyCode.Space;

        public float xpPerZoneSecond = DefaultXpPerZoneSecond;
        public float xpEffortCap = DefaultXpEffortCap;
        public float xpSuccess = DefaultXpSuccess;
        public float difficulty = DefaultDifficulty;
        public float cooldownHours = DefaultCooldownHours;
        public bool moodBuff = true;
        public bool notifyFishingStarted;
        // The two controls that reel in. Each is a keyboard key or a mouse button.
        public KeyCode reelKey1 = DefaultReelKey1;
        public KeyCode reelKey2 = DefaultReelKey2;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref xpPerZoneSecond, "xpPerZoneSecond", DefaultXpPerZoneSecond);
            Scribe_Values.Look(ref xpEffortCap, "xpEffortCap", DefaultXpEffortCap);
            Scribe_Values.Look(ref xpSuccess, "xpSuccess", DefaultXpSuccess);
            Scribe_Values.Look(ref difficulty, "difficulty", DefaultDifficulty);
            Scribe_Values.Look(ref cooldownHours, "cooldownHours", DefaultCooldownHours);
            Scribe_Values.Look(ref moodBuff, "moodBuff", true);
            Scribe_Values.Look(ref notifyFishingStarted, "notifyFishingStarted", false);
            Scribe_Values.Look(ref reelKey1, "reelKey1", DefaultReelKey1);
            Scribe_Values.Look(ref reelKey2, "reelKey2", DefaultReelKey2);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && (!ReelControls.CanBind(reelKey1) || !ReelControls.CanBind(reelKey2) || reelKey1 == reelKey2))
            {
                // A damaged or hand-edited settings file: go back to the defaults.
                reelKey1 = DefaultReelKey1;
                reelKey2 = DefaultReelKey2;
            }
        }

        public void Reset()
        {
            xpPerZoneSecond = DefaultXpPerZoneSecond;
            xpEffortCap = DefaultXpEffortCap;
            xpSuccess = DefaultXpSuccess;
            difficulty = DefaultDifficulty;
            cooldownHours = DefaultCooldownHours;
            moodBuff = true;
            notifyFishingStarted = false;
            reelKey1 = DefaultReelKey1;
            reelKey2 = DefaultReelKey2;
        }
    }

    /// <summary>The reel controls: reading them, naming them, and what can be bound.</summary>
    public static class ReelControls
    {
        /// <summary>True while either reel control is held.</summary>
        public static bool Held()
        {
            var s = HandsOnFishingMod.Settings;
            return IsHeld(s.reelKey1) || IsHeld(s.reelKey2);
        }

        public static bool IsHeld(KeyCode key)
        {
            if (IsMouseButton(key))
            {
                return Input.GetMouseButton(key - KeyCode.Mouse0);
            }
            return key != KeyCode.None && Input.GetKey(key);
        }

        public static bool IsMouseButton(KeyCode key) => key >= KeyCode.Mouse0 && key <= KeyCode.Mouse6;

        /// <summary>Escape always cancels in RimWorld, so it can't reel.</summary>
        public static bool CanBind(KeyCode key) => key != KeyCode.None && key != KeyCode.Escape;

        /// <summary>The control's name for the player, such as "left mouse" or "Space".</summary>
        public static string Label(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Mouse0: return "HOF_Key_LeftMouse".Translate();
                case KeyCode.Mouse1: return "HOF_Key_RightMouse".Translate();
                case KeyCode.Mouse2: return "HOF_Key_MiddleMouse".Translate();
            }
            if (IsMouseButton(key))
            {
                return "HOF_Key_MouseButton".Translate(key - KeyCode.Mouse0 + 1);
            }
            return key.ToStringReadable();
        }
    }

    public class HandsOnFishingMod : Mod
    {
        public static HandsOnFishingSettings Settings { get; private set; }

        public HandsOnFishingMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<HandsOnFishingSettings>();
        }

        public override string SettingsCategory() => "HOF_SettingsCategory".Translate();

        // Which reel control is waiting for a key or mouse button: 0 for none, else 1 or 2.
        private static int waitingForControl;

        // How far each group's settings are indented under its heading.
        private const float GroupIndent = 20f;

        // Height of the divider between groups. Less than RimWorld's usual 12, so all the settings fit
        // in a full-size window without scrolling.
        private const float DividerGap = 8f;

        // The settings' scroll position, and their height the last time they were drawn.
        private static Vector2 scrollPosition;
        private static float contentHeight;

        public override void WriteSettings()
        {
            // Called when the settings window closes, for example by pressing Escape.
            waitingForControl = 0;
            base.WriteSettings();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var s = Settings;
            CaptureReelControl(s);

            // RimWorld doesn't scroll mod settings, and shrinks the window on short screens,
            // so scroll here. The scrollbar only appears when the settings don't fit.
            var view = new Rect(0f, 0f, inRect.width - 16f, Mathf.Max(contentHeight, inRect.height));
            Widgets.BeginScrollView(inRect, ref scrollPosition, view);
            // One column only: otherwise, rows that don't fit go in a second column, out of sight.
            var list = new Listing_Standard { maxOneColumn = true };
            list.Begin(view);

            GroupHeading(list, "HOF_Setting_GroupControls".Translate(), first: true);
            ReelControlRow(list, 1, s.reelKey1, HandsOnFishingSettings.DefaultReelKey1);
            ReelControlRow(list, 2, s.reelKey2, HandsOnFishingSettings.DefaultReelKey2);

            GroupHeading(list, "HOF_Setting_GroupDifficulty".Translate());
            s.difficulty = Mathf.Round(Slider(list,
                "HOF_Setting_Difficulty".Translate(s.difficulty.ToStringPercent()),
                s.difficulty, 0.5f, HandsOnFishingSettings.MaxDifficulty, HandsOnFishingSettings.DefaultDifficulty, null, "HOF_Setting_DifficultyDesc".Translate()) * 20f) / 20f;
            list.Label("HOF_Setting_DifficultyXp".Translate(XpRules.DifficultyMultiplier(s.difficulty).ToString("0.##")));

            // Landing pays the landing amount; only a lost fight uses the two settings after it.
            GroupHeading(list, "HOF_Setting_GroupXp".Translate());
            s.xpSuccess = Mathf.Round(Slider(list,
                "HOF_Setting_XpSuccess".Translate(s.xpSuccess.ToString("0")),
                s.xpSuccess, 0f, 2000f, HandsOnFishingSettings.DefaultXpSuccess, "0") / 10f) * 10f;
            s.xpPerZoneSecond = Mathf.Round(Slider(list,
                "HOF_Setting_XpPerZoneSecond".Translate(s.xpPerZoneSecond.ToString("0")),
                s.xpPerZoneSecond, 0f, 50f, HandsOnFishingSettings.DefaultXpPerZoneSecond, "0"));
            s.xpEffortCap = Mathf.Round(Slider(list,
                "HOF_Setting_XpEffortCap".Translate(s.xpEffortCap.ToString("0")),
                s.xpEffortCap, 0f, 1000f, HandsOnFishingSettings.DefaultXpEffortCap, "0") / 10f) * 10f;
            list.Label("HOF_Setting_Note".Translate());

            GroupHeading(list, "HOF_Setting_GroupAfter".Translate());
            s.cooldownHours = Mathf.Round(Slider(list,
                "HOF_Setting_CooldownHours".Translate(s.cooldownHours.ToString("0")),
                s.cooldownHours, 0f, 24f, HandsOnFishingSettings.DefaultCooldownHours, "0"));
            list.CheckboxLabeled("HOF_Setting_MoodBuff".Translate(), ref s.moodBuff);

            GroupHeading(list, "HOF_Setting_GroupNotifications".Translate());
            list.CheckboxLabeled("HOF_Setting_NotifyFishingStarted".Translate(), ref s.notifyFishingStarted, "HOF_Setting_NotifyFishingStartedDesc".Translate());

            EndGroup(list);
            list.GapLine(DividerGap);
            if (list.ButtonText("HOF_Setting_Reset".Translate()))
            {
                s.Reset();
            }

            contentHeight = list.CurHeight;
            list.End();
            Widgets.EndScrollView();
        }

        /// <summary>
        /// Starts a group: ends the one before it with a divider line, then shows the heading
        /// in medium text and indents the group's settings under it.
        /// </summary>
        private static void GroupHeading(Listing_Standard list, string heading, bool first = false)
        {
            if (!first)
            {
                EndGroup(list);
                list.GapLine(DividerGap);
            }
            Text.Font = GameFont.Medium;
            list.Label(heading);
            Text.Font = GameFont.Small;
            // Indent only moves rows right, so narrow the column too, or rows spill off the right edge.
            list.Indent(GroupIndent);
            list.ColumnWidth -= GroupIndent;
        }

        private static void EndGroup(Listing_Standard list)
        {
            list.Outdent(GroupIndent);
            list.ColumnWidth += GroupIndent;
        }

        /// <summary>A reel control's name, and a button showing what it's bound to. Click it to change it.</summary>
        private static void ReelControlRow(Listing_Standard list, int control, KeyCode key, KeyCode defaultKey)
        {
            Rect row = list.GetRect(30f);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(row.LeftHalf(), "HOF_Setting_ReelKey".Translate(control));
            Text.Anchor = TextAnchor.UpperLeft;

            string shown = waitingForControl == control ? (string)"HOF_Setting_PressKey".Translate() : ReelControls.Label(key);
            if (Widgets.ButtonText(row.RightHalf(), shown))
            {
                waitingForControl = control;
            }
            TooltipHandler.TipRegion(row, "HOF_Setting_ReelKeyDesc".Translate(ReelControls.Label(defaultKey)));
            list.Gap(list.verticalSpacing);
        }

        /// <summary>
        /// While a reel control waits, binds it to the next key or mouse button pressed. If the
        /// other control already has it, the two swap, so they never share one.
        /// </summary>
        private static void CaptureReelControl(HandsOnFishingSettings s)
        {
            Event e = Event.current;
            if (waitingForControl == 0)
            {
                return;
            }
            KeyCode pressed = KeyCode.None;
            if (e.type == EventType.KeyDown)
            {
                pressed = e.keyCode;
            }
            else if (e.type == EventType.MouseDown)
            {
                pressed = KeyCode.Mouse0 + e.button;
            }
            if (!ReelControls.CanBind(pressed) || pressed > KeyCode.Mouse6)
            {
                return;
            }

            if (waitingForControl == 1)
            {
                if (s.reelKey2 == pressed)
                {
                    s.reelKey2 = s.reelKey1;
                }
                s.reelKey1 = pressed;
            }
            else
            {
                if (s.reelKey1 == pressed)
                {
                    s.reelKey1 = s.reelKey2;
                }
                s.reelKey2 = pressed;
            }
            waitingForControl = 0;
            e.Use();
        }

        private static readonly Color DefaultMarkColor = new Color(1f, 1f, 1f, 0.6f);

        /// <summary>
        /// A labeled slider laid out like Listing_Standard.SliderLabeled, with a small mark
        /// on the rail where the default value is. The default's tooltip uses defaultFormat,
        /// or shows it as a percentage if that is null.
        /// </summary>
        private static float Slider(Listing_Standard list, string label, float value, float min, float max, float defaultValue, string defaultFormat, string description = null)
        {
            Rect row = list.GetRect(30f);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(row.LeftHalf(), label);
            Text.Anchor = TextAnchor.UpperLeft;

            Rect slider = row.RightHalf();
            // Match Widgets.HorizontalSlider: the rail is inset 6 px each side and sits in the
            // middle of the row. Drawn first, so the slider's handle covers it.
            float railCenterY = slider.y + Mathf.Round((slider.height - 10f) / 2f) + 6f;
            float markX = slider.x + 6f + (slider.width - 12f) * Mathf.InverseLerp(min, max, defaultValue);
            Widgets.DrawBoxSolid(new Rect(markX - 1f, railCenterY - 9f, 2f, 18f), DefaultMarkColor);

            float result = Widgets.HorizontalSlider(slider, value, min, max, middleAlignment: true);
            string shown = defaultFormat == null ? defaultValue.ToStringPercent() : defaultValue.ToString(defaultFormat);
            string tip = "HOF_Setting_Default".Translate(shown);
            TooltipHandler.TipRegion(row, description.NullOrEmpty() ? tip : description + "\n\n" + tip);
            list.Gap(list.verticalSpacing);
            return result;
        }
    }
}
