using Xunit;

namespace HandsOnFishing.Tests
{
    public class XpRulesTests
    {
        // The mod's defaults: 15 XP per second in the zone, up to 300, and 500 for landing.
        private const float PerSecond = 15f;
        private const float Cap = 300f;
        private const float Landing = 500f;

        private static float BaseXp(MinigameOutcome outcome, float zoneSeconds, float cap = Cap)
        {
            return XpRules.BaseXp(outcome, zoneSeconds, PerSecond, cap, Landing);
        }

        [Fact]
        public void Landing_pays_the_landing_amount_however_long_the_fight()
        {
            Assert.Equal(Landing, BaseXp(MinigameOutcome.Landed, 0f));
            Assert.Equal(Landing, BaseXp(MinigameOutcome.Landed, 10f));
            Assert.Equal(Landing, BaseXp(MinigameOutcome.Landed, 1000f));
        }

        [Theory]
        [InlineData(MinigameOutcome.Escaped)]
        [InlineData(MinigameOutcome.LineSnapped)]
        [InlineData(MinigameOutcome.Abandoned)]
        public void A_lost_fight_pays_for_time_in_the_zone_up_to_the_cap(MinigameOutcome outcome)
        {
            Assert.Equal(0f, BaseXp(outcome, 0f));
            Assert.Equal(150f, BaseXp(outcome, 10f));
            Assert.Equal(Cap, BaseXp(outcome, 1000f));
        }

        [Fact]
        public void Landing_never_pays_less_than_losing_even_if_the_cap_is_set_above_it()
        {
            const float HighCap = 1000f;
            float lost = BaseXp(MinigameOutcome.Escaped, 60f, HighCap);
            float landed = BaseXp(MinigameOutcome.Landed, 60f, HighCap);

            Assert.Equal(900f, lost);
            Assert.Equal(900f, landed);
        }

        [Fact]
        public void Negative_zone_time_pays_nothing()
        {
            Assert.Equal(0f, BaseXp(MinigameOutcome.Escaped, -5f));
        }

        [Theory]
        [InlineData(0.5f, 0.75f)]
        [InlineData(0.75f, 0.875f)]
        [InlineData(1f, 1f)]
        [InlineData(1.25f, 1.25f)]
        [InlineData(1.5f, 1.5f)]
        [InlineData(2f, 2f)]
        public void Difficulty_multiplies_xp_softly_below_normal_and_fully_above(float difficulty, float expected)
        {
            Assert.Equal(expected, XpRules.DifficultyMultiplier(difficulty), 3);
        }

        [Fact]
        public void A_harder_setting_never_multiplies_xp_by_less()
        {
            float previous = 0f;
            for (float difficulty = 0.5f; difficulty <= 2f; difficulty += 0.05f)
            {
                float multiplier = XpRules.DifficultyMultiplier(difficulty);
                Assert.True(multiplier >= previous, $"At {difficulty:0.00} the multiplier fell to {multiplier}.");
                previous = multiplier;
            }
        }

        // RimWorld's XP to level up: 1000 from level 0, rising by 1000 a level to 10000 from
        // level 9, then by 2000 a level to 30000 from level 19.
        private static float XpRequired(int level) => level <= 9 ? 1000f + 1000f * level : 10000f + 2000f * (level - 9);

        [Fact]
        public void Progress_shows_the_gain_after_the_earlier_progress()
        {
            // Level 1 needs 2000 XP: 500 earlier, then 262 gained.
            SkillProgress p = XpRules.Progress(1, 500f, 262f, XpRequired);
            Assert.Equal(0, p.LevelsGained);
            Assert.Equal(0.25f, p.StartFraction, 3);
            Assert.Equal(0.381f, p.EndFraction, 3);
        }

        [Fact]
        public void Progress_carries_over_into_the_next_levels()
        {
            // From 900 of 1000 at level 0, gaining 2400: 100 finishes level 0, 2000 finishes
            // level 1, and 300 of level 2's 3000 is left.
            SkillProgress p = XpRules.Progress(0, 900f, 2400f, XpRequired);
            Assert.Equal(2, p.LevelsGained);
            Assert.Equal(0f, p.StartFraction);
            Assert.Equal(0.1f, p.EndFraction, 3);
        }

        [Fact]
        public void Progress_at_the_top_level_stops_just_short_of_full()
        {
            SkillProgress p = XpRules.Progress(20, 29000f, 5000f, XpRequired);
            Assert.Equal(0, p.LevelsGained);
            Assert.True(p.EndFraction < 1f);
        }

        [Fact]
        public void Progress_treats_skill_loss_below_zero_as_an_empty_bar()
        {
            SkillProgress p = XpRules.Progress(5, -300f, 600f, XpRequired);
            Assert.Equal(0f, p.StartFraction);
            Assert.Equal(0.1f, p.EndFraction, 3);
        }

        [Fact]
        public void Closing_before_play_begins_counts_as_cancelled()
        {
            Assert.True(XpRules.WasCancelled(MinigameOutcome.Abandoned, 0f));
            Assert.False(XpRules.WasCancelled(MinigameOutcome.Abandoned, 0.5f));
            Assert.False(XpRules.WasCancelled(MinigameOutcome.Escaped, 0f));
        }
    }
}
