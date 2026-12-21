using System;
using System.Linq;
using Xunit;

namespace HandsOnFishing.Tests
{
    public class FishingMinigameTests
    {
        private const float Tick = 1f / 60f;

        private static FishingMinigame NewGame(int skill = 5, CatchRarity rarity = CatchRarity.Common, float difficulty = 1f, int seed = 1)
        {
            return new FishingMinigame(skill, rarity, difficulty, new Random(seed));
        }

        /// <summary>
        /// Plays many games of one fight style, following the fish, and returns the share of
        /// time the fish was nearly still and the share it spent in the bottom third.
        /// </summary>
        private static (double Still, double Low) StyleMovement(FightStyle style)
        {
            int ticks = 0, still = 0, low = 0;
            for (int seed = 0; ticks < 60 * 600; seed++)
            {
                var game = NewGame(skill: 10, seed: seed);
                if (game.Style != style)
                {
                    continue;
                }
                game.Start();
                while (game.Outcome == MinigameOutcome.InProgress && game.Elapsed < 30f)
                {
                    float before = game.FishPos;
                    game.Step(Tick, reeling: game.FishPos > (game.ZonePos + game.ZoneTop) / 2f);
                    if (game.CountingDown)
                    {
                        continue;
                    }
                    ticks++;
                    if (Math.Abs(game.FishPos - before) / Tick < 0.05f)
                    {
                        still++;
                    }
                    if (game.FishPos < 1f / 3f)
                    {
                        low++;
                    }
                }
            }
            return ((double)still / ticks, (double)low / ticks);
        }

        [Theory]
        [InlineData(0.5f, 0.2f)]
        [InlineData(1f, 0.2f)]
        [InlineData(1.5f, 0.18f)]
        [InlineData(2f, 0.16f)]
        public void The_catch_bar_fills_more_slowly_only_above_normal_difficulty(float difficulty, float fillPerSecond)
        {
            var game = NewGame(difficulty: difficulty);
            game.Start();
            game.Step(FishingMinigame.CountdownSeconds, reeling: false);
            float start = game.Progress;

            // Right after the countdown the fish is in the middle of the zone, so a few ticks fill the bar.
            const int Ticks = 6;
            for (int i = 0; i < Ticks; i++)
            {
                game.Step(Tick, reeling: false);
                Assert.True(game.FishInZone);
            }

            Assert.Equal(fillPerSecond * Ticks * Tick, game.Progress - start, 4);
        }

        [Fact]
        public void Fish_tire_as_the_fight_goes_on()
        {
            // Average fish speed in the first 10 seconds of play and after 40. The player follows
            // the fish only while the catch bar is under half, so games last. Tiring depends on
            // time, not on the catch bar.
            double early = 0, late = 0;
            int earlyTicks = 0, lateTicks = 0;
            for (int seed = 0; seed < 300; seed++)
            {
                var game = NewGame(skill: 20, difficulty: 0.5f, seed: seed);
                game.Start();
                while (game.Outcome == MinigameOutcome.InProgress && game.PlaySeconds < 50f)
                {
                    float before = game.FishPos;
                    bool follow = game.Progress < 0.5f;
                    game.Step(Tick, reeling: follow && game.FishPos > (game.ZonePos + game.ZoneTop) / 2f);
                    double speed = Math.Abs(game.FishPos - before) / Tick;
                    if (game.CountingDown || game.Surging)
                    {
                        continue;
                    }
                    if (game.PlaySeconds < 10f)
                    {
                        early += speed;
                        earlyTicks++;
                    }
                    else if (game.PlaySeconds > 40f)
                    {
                        late += speed;
                        lateTicks++;
                    }
                }
            }

            Assert.True(lateTicks > 0, "No game lasted past 40 seconds.");
            Assert.Equal(0f, NewGame().Tiredness);
            Assert.True(late / lateTicks < 0.75 * (early / earlyTicks), $"Early {early / earlyTicks:0.00}/s, late {late / lateTicks:0.00}/s.");
        }

        [Fact]
        public void Each_fight_style_moves_in_its_own_way()
        {
            var steady = StyleMovement(FightStyle.Steady);
            var darter = StyleMovement(FightStyle.Darter);
            var diver = StyleMovement(FightStyle.Diver);

            // Darters hold still between dashes; Steady fish never stop.
            Assert.True(darter.Still > 0.2, $"Darters were still {darter.Still:P0} of the time.");
            Assert.True(steady.Still < 0.1, $"Steady fish were still {steady.Still:P0} of the time.");
            // Divers hug the bottom.
            Assert.True(diver.Low > 1.5 * steady.Low, $"Divers spent {diver.Low:P0} low, Steady fish {steady.Low:P0}.");
            Assert.True(diver.Low > 1.5 * darter.Low, $"Divers spent {diver.Low:P0} low, Darters {darter.Low:P0}.");
        }

        [Fact]
        public void Nothing_moves_until_Start_is_pressed()
        {
            var game = NewGame();
            float zone = game.ZonePos, fish = game.FishPos, progress = game.Progress;

            for (int i = 0; i < 600; i++)
            {
                game.Step(Tick, reeling: true);
            }

            Assert.False(game.Started);
            Assert.Equal(0f, game.Elapsed);
            Assert.Equal(zone, game.ZonePos);
            Assert.Equal(fish, game.FishPos);
            Assert.Equal(progress, game.Progress);
        }

        [Fact]
        public void The_countdown_freezes_the_game_and_awards_no_zone_time()
        {
            var game = NewGame();
            float zone = game.ZonePos, fish = game.FishPos, progress = game.Progress;
            game.Start();

            while (game.Elapsed < FishingMinigame.CountdownSeconds - 0.1f)
            {
                game.Step(Tick, reeling: true);
            }

            Assert.True(game.CountingDown);
            Assert.Equal(0f, game.PlaySeconds);
            Assert.Equal(0f, game.ZoneSeconds);
            Assert.Equal(zone, game.ZonePos);
            Assert.Equal(fish, game.FishPos);
            Assert.Equal(progress, game.Progress);
        }

        [Fact]
        public void The_zone_and_fish_both_start_in_the_middle()
        {
            var game = NewGame();
            Assert.Equal(0.5f, (game.ZonePos + game.ZoneTop) / 2f, 3);
            Assert.Equal(0.5f, game.FishPos, 3);
            Assert.True(game.FishInZone);
        }

        [Fact]
        public void The_same_seed_plays_the_same_game()
        {
            var a = NewGame(seed: 42);
            var b = NewGame(seed: 42);
            a.Start();
            b.Start();
            var input = new Random(7);
            while (a.Outcome == MinigameOutcome.InProgress && a.Elapsed < 120f)
            {
                bool reel = input.NextDouble() < 0.5;
                a.Step(Tick, reel);
                b.Step(Tick, reel);
            }

            Assert.Equal(a.Outcome, b.Outcome);
            Assert.Equal(a.Elapsed, b.Elapsed);
            Assert.Equal(a.FishPos, b.FishPos);
        }

        /// <summary>
        /// Random play across many seeds and settings: every value stays in range, and the
        /// outcome always matches the meter that ended the game.
        /// </summary>
        [Fact]
        public void Random_play_keeps_every_value_in_range_and_outcomes_consistent()
        {
            var settings =
                from skill in new[] { 0, 10, 20 }
                from rarity in new[] { CatchRarity.Common, CatchRarity.Rare }
                from difficulty in new[] { 0.5f, 1.5f }
                from seed in Enumerable.Range(0, 10)
                select (skill, rarity, difficulty, seed);

            foreach (var (skill, rarity, difficulty, seed) in settings)
            {
                var game = NewGame(skill, rarity, difficulty, seed);
                var input = new Random(seed + 1000);
                game.Start();
                bool reel = false;
                while (game.Outcome == MinigameOutcome.InProgress && game.Elapsed < 180f)
                {
                    if (input.NextDouble() < 0.1)
                    {
                        reel = !reel;
                    }
                    game.Step(Tick, reel);

                    Assert.InRange(game.ZonePos, 0f, 1f - game.ZoneHeight + 1e-4f);
                    Assert.InRange(game.FishPos, 0f, 1f);
                    Assert.InRange(game.Progress, 0f, 1f);
                    Assert.InRange(game.Tension, 0f, 1f);
                    Assert.True(game.ZoneSeconds <= game.PlaySeconds + 1e-3f);
                }

                switch (game.Outcome)
                {
                    case MinigameOutcome.Landed: Assert.Equal(1f, game.Progress, 3); break;
                    case MinigameOutcome.Escaped: Assert.Equal(0f, game.Progress, 3); break;
                    case MinigameOutcome.LineSnapped: Assert.Equal(1f, game.Tension, 3); break;
                }
            }
        }

        [Fact]
        public void Abandoning_ends_the_game_and_stops_it()
        {
            var game = NewGame();
            game.Start();
            game.Abandon();
            float elapsed = game.Elapsed;
            game.Step(1f, reeling: true);

            Assert.Equal(MinigameOutcome.Abandoned, game.Outcome);
            Assert.Equal(elapsed, game.Elapsed);
        }

        [Fact]
        public void Rarer_catches_are_stronger_on_average()
        {
            float common = AverageStrength(CatchRarity.Common, 1f);
            float uncommon = AverageStrength(CatchRarity.Uncommon, 1f);
            float rare = AverageStrength(CatchRarity.Rare, 1f);

            Assert.True(common < uncommon, $"common {common} vs uncommon {uncommon}");
            Assert.True(uncommon < rare, $"uncommon {uncommon} vs rare {rare}");
        }

        [Fact]
        public void Higher_difficulty_means_stronger_fish_and_a_smaller_zone()
        {
            Assert.True(AverageStrength(CatchRarity.Common, 0.5f) < AverageStrength(CatchRarity.Common, 1f));
            Assert.True(AverageStrength(CatchRarity.Common, 1f) < AverageStrength(CatchRarity.Common, 1.5f));

            Assert.True(NewGame(difficulty: 0.5f).ZoneHeight > NewGame(difficulty: 1f).ZoneHeight);
            Assert.True(NewGame(difficulty: 1f).ZoneHeight > NewGame(difficulty: 1.5f).ZoneHeight);
        }

        [Fact]
        public void More_skill_means_a_bigger_zone_and_skill_is_capped_at_0_to_20()
        {
            Assert.True(NewGame(skill: 0).ZoneHeight < NewGame(skill: 10).ZoneHeight);
            Assert.True(NewGame(skill: 10).ZoneHeight < NewGame(skill: 20).ZoneHeight);

            // Some mods allow skills above 20, and a broken pawn could report below 0.
            Assert.Equal(NewGame(skill: 20).ZoneHeight, NewGame(skill: 30).ZoneHeight);
            Assert.Equal(NewGame(skill: 0).ZoneHeight, NewGame(skill: -5).ZoneHeight);
        }

        [Fact]
        public void Strength_stays_between_0_and_1_at_the_slider_extremes()
        {
            foreach (var rarity in new[] { CatchRarity.Common, CatchRarity.Rare })
            {
                foreach (float difficulty in new[] { 0.5f, 1.5f })
                {
                    for (int seed = 0; seed < 50; seed++)
                    {
                        Assert.InRange(NewGame(rarity: rarity, difficulty: difficulty, seed: seed).Strength, 0f, 1f);
                    }
                }
            }
        }

        /// <summary>
        /// A guard against tuning mistakes: a player who tracks the fish closely and eases off
        /// during surges should usually win an easy game, and a player who never reels should
        /// usually lose. MECHANICS.md has the detailed numbers from the balance bot.
        /// </summary>
        [Fact]
        public void A_careful_player_usually_wins_an_easy_game_and_an_idle_one_usually_loses()
        {
            const int Games = 200;
            int carefulWins = Enumerable.Range(0, Games).Count(seed =>
                Play(NewGame(skill: 20, difficulty: 0.5f, seed: seed), CarefulPlayer) == MinigameOutcome.Landed);
            int idleWins = Enumerable.Range(0, Games).Count(seed =>
                Play(NewGame(skill: 0, difficulty: 1f, seed: seed), _ => false) == MinigameOutcome.Landed);

            Assert.True(carefulWins >= Games * 0.9, $"careful player won {carefulWins} of {Games}");
            Assert.True(idleWins <= Games * 0.1, $"idle player won {idleWins} of {Games}");
        }

        private static bool CarefulPlayer(FishingMinigame game)
        {
            if (game.FishInZone && (game.SurgeWarning || game.Surging))
            {
                return false;
            }
            return game.FishPos > (game.ZonePos + game.ZoneTop) / 2f;
        }

        private static MinigameOutcome Play(FishingMinigame game, Func<FishingMinigame, bool> player)
        {
            game.Start();
            while (game.Outcome == MinigameOutcome.InProgress && game.Elapsed < 180f)
            {
                game.Step(Tick, player(game));
            }
            return game.Outcome;
        }

        private static float AverageStrength(CatchRarity rarity, float difficulty)
        {
            return Enumerable.Range(0, 200).Average(seed => NewGame(rarity: rarity, difficulty: difficulty, seed: seed).Strength);
        }
    }
}
