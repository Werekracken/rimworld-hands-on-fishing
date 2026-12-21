using System;
using System.Collections.Generic;
using System.Globalization;
using HandsOnFishing;

// Plays the minigame with simulated players and prints how often each one lands the fish.
//
// Usage: dotnet run -c Release -- [--difficulty 0.5,1,1.5] [--skills 0,2,5,10,20] [--games 1000]
//
// Each row is one player at one Difficulty setting and Animals skill. For each rarity it shows
// the share of games landed and the average game length. Games use fixed seeds, so the same
// rules always give the same numbers.

var options = ParseArgs(args);
float[] difficulties = ParseList(options, "difficulty", "1", s => float.Parse(s, CultureInfo.InvariantCulture));
int[] skills = ParseList(options, "skills", "0,2,5,10,20", int.Parse);
int games = int.Parse(options.GetValueOrDefault("games", "1000"));

var players = new[]
{
    // Reacts about 0.22 s after something changes, misjudges the fish's position a little,
    // and ignores surge warnings in 30% of games.
    new Player("average", ReactSeconds: 0.22f, IgnoresSurgesChance: 0.3, AimError: 0.04f, Lead: 0.1f),
    // Has played games like this before: quicker, more accurate, rarely ignores surges.
    new Player("experienced", ReactSeconds: 0.17f, IgnoresSurgesChance: 0.1, AimError: 0.025f, Lead: 0.15f),
};
var rarities = new[] { CatchRarity.Common, CatchRarity.Uncommon, CatchRarity.Rare };

const float Tick = 1f / 60f;
const float MaxGameSeconds = 180f;

foreach (float difficulty in difficulties)
{
    foreach (var player in players)
    {
        foreach (int skill in skills)
        {
            string line = $"Difficulty {difficulty * 100,3:0}%  {player.Name,-11}  Animals {skill,2}:";
            foreach (var rarity in rarities)
            {
                var rng = new Random(skill * 7 + 1);
                int landed = 0;
                int snapped = 0;
                double seconds = 0;
                for (int g = 0; g < games; g++)
                {
                    var game = new FishingMinigame(skill, rarity, difficulty, rng);
                    game.Start();
                    var outcome = Play(game, player, rng, Tick, MaxGameSeconds);
                    if (outcome == MinigameOutcome.Landed)
                    {
                        landed++;
                    }
                    else if (outcome == MinigameOutcome.LineSnapped)
                    {
                        snapped++;
                    }
                    seconds += game.PlaySeconds;
                }
                line += $"  {rarity,-8} {100.0 * landed / games,5:0.0}% snap {100.0 * snapped / games,4:0.0}% {seconds / games,4:0.0}s";
            }
            Console.WriteLine(line);
        }
    }
}

// The player only looks at the game every ReactSeconds, then holds that decision until the next look.
static MinigameOutcome Play(FishingMinigame game, Player player, Random rng, float tick, float maxSeconds)
{
    bool ignoresSurges = rng.NextDouble() < player.IgnoresSurgesChance;
    bool reel = false;
    float sinceLook = 0f;
    float previousZone = game.ZonePos;
    while (game.Outcome == MinigameOutcome.InProgress && game.Elapsed < maxSeconds)
    {
        float zoneSpeed = (game.ZonePos - previousZone) / tick;
        previousZone = game.ZonePos;
        sinceLook += tick;
        if (sinceLook >= player.ReactSeconds)
        {
            sinceLook = 0f;
            float aimError = (float)(rng.NextDouble() * 2 - 1) * player.AimError;
            // Aim the zone's middle at the fish, allowing for where the zone is heading.
            float zoneMiddle = (game.ZonePos + game.ZoneTop) / 2f + zoneSpeed * player.Lead;
            reel = game.FishPos + aimError > zoneMiddle;
            // Ease off during a surge, unless this player ignores surges this game.
            if (!ignoresSurges && (game.SurgeWarning || game.Surging) && game.FishInZone)
            {
                reel = false;
            }
        }
        game.Step(tick, reel);
    }
    return game.Outcome;
}

static Dictionary<string, string> ParseArgs(string[] args)
{
    var result = new Dictionary<string, string>();
    for (int i = 0; i + 1 < args.Length; i += 2)
    {
        result[args[i].TrimStart('-')] = args[i + 1];
    }
    return result;
}

static T[] ParseList<T>(Dictionary<string, string> options, string name, string fallback, Func<string, T> parse) =>
    Array.ConvertAll(options.GetValueOrDefault(name, fallback).Split(','), s => parse(s.Trim()));

sealed record Player(string Name, float ReactSeconds, double IgnoresSurgesChance, float AimError, float Lead);
