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
        public const float DefaultCooldownHours = 6f;

        public float xpPerZoneSecond = DefaultXpPerZoneSecond;
        public float xpEffortCap = DefaultXpEffortCap;
        public float xpSuccess = DefaultXpSuccess;
        public float difficulty = DefaultDifficulty;
        public float cooldownHours = DefaultCooldownHours;
        public bool moodBuff = true;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref xpPerZoneSecond, "xpPerZoneSecond", DefaultXpPerZoneSecond);
            Scribe_Values.Look(ref xpEffortCap, "xpEffortCap", DefaultXpEffortCap);
            Scribe_Values.Look(ref xpSuccess, "xpSuccess", DefaultXpSuccess);
            Scribe_Values.Look(ref difficulty, "difficulty", DefaultDifficulty);
            Scribe_Values.Look(ref cooldownHours, "cooldownHours", DefaultCooldownHours);
            Scribe_Values.Look(ref moodBuff, "moodBuff", true);
        }

        public void Reset()
        {
            xpPerZoneSecond = DefaultXpPerZoneSecond;
            xpEffortCap = DefaultXpEffortCap;
            xpSuccess = DefaultXpSuccess;
            difficulty = DefaultDifficulty;
            cooldownHours = DefaultCooldownHours;
            moodBuff = true;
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

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var s = Settings;
            var list = new Listing_Standard();
            list.Begin(inRect);

            // Landing pays the landing amount; only a lost fight uses the two settings after it.
            s.xpSuccess = Mathf.Round(Slider(list,
                "HOF_Setting_XpSuccess".Translate(s.xpSuccess.ToString("0")),
                s.xpSuccess, 0f, 2000f, HandsOnFishingSettings.DefaultXpSuccess, "0") / 10f) * 10f;
            s.xpPerZoneSecond = Mathf.Round(Slider(list,
                "HOF_Setting_XpPerZoneSecond".Translate(s.xpPerZoneSecond.ToString("0")),
                s.xpPerZoneSecond, 0f, 50f, HandsOnFishingSettings.DefaultXpPerZoneSecond, "0"));
            s.xpEffortCap = Mathf.Round(Slider(list,
                "HOF_Setting_XpEffortCap".Translate(s.xpEffortCap.ToString("0")),
                s.xpEffortCap, 0f, 1000f, HandsOnFishingSettings.DefaultXpEffortCap, "0") / 10f) * 10f;
            s.difficulty = Mathf.Round(Slider(list,
                "HOF_Setting_Difficulty".Translate(s.difficulty.ToStringPercent()),
                s.difficulty, 0.5f, 1.5f, HandsOnFishingSettings.DefaultDifficulty, null) * 20f) / 20f;

            s.cooldownHours = Mathf.Round(Slider(list,
                "HOF_Setting_CooldownHours".Translate(s.cooldownHours.ToString("0")),
                s.cooldownHours, 0f, 24f, HandsOnFishingSettings.DefaultCooldownHours, "0"));

            list.Gap();
            list.CheckboxLabeled("HOF_Setting_MoodBuff".Translate(), ref s.moodBuff);

            list.Gap();
            list.Label("HOF_Setting_Note".Translate());

            list.Gap();
            if (list.ButtonText("HOF_Setting_Reset".Translate()))
            {
                s.Reset();
            }

            list.End();
        }

        private static readonly Color DefaultMarkColor = new Color(1f, 1f, 1f, 0.6f);

        /// <summary>
        /// A labeled slider laid out like Listing_Standard.SliderLabeled, with a small mark
        /// on the rail where the default value is. The default's tooltip uses defaultFormat,
        /// or shows it as a percentage if that is null.
        /// </summary>
        private static float Slider(Listing_Standard list, string label, float value, float min, float max, float defaultValue, string defaultFormat)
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
            TooltipHandler.TipRegion(row, "HOF_Setting_Default".Translate(shown));
            list.Gap(list.verticalSpacing);
            return result;
        }
    }
}
