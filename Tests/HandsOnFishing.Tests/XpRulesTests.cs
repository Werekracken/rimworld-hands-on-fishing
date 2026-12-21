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

        [Fact]
        public void Closing_before_play_begins_counts_as_cancelled()
        {
            Assert.True(XpRules.WasCancelled(MinigameOutcome.Abandoned, 0f));
            Assert.False(XpRules.WasCancelled(MinigameOutcome.Abandoned, 0.5f));
            Assert.False(XpRules.WasCancelled(MinigameOutcome.Escaped, 0f));
        }
    }
}
