using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace HandsOnFishing.Tests
{
    /// <summary>    /// Integration tests: they check what the mod assumes about RimWorld and Odyssey that the C# compiler can't check:
    /// names it finds by reflection or by string, the order the game rolls a catch in, the XML
    /// it patches, and the pictures it loads. Run these after every game update.
    ///
    /// They read the installed game's files without running it. Where RimWorld isn't installed
    /// (such as GitHub CI) they're skipped. Set RIMWORLD_DIR if it's installed somewhere other
    /// than the default Steam folder.
    /// </summary>
    [Trait("Category", "Integration")]
    public class GameIntegrationTests
    {
        private const string FishDriver = "RimWorld.JobDriver_Fish";

        [RimWorldFact]
        public void JobDriver_keeps_its_toils_in_a_private_field_named_toils()
        {
            // FishingJob reads it by reflection to find the fishing steps by name.
            Assert.Contains("toils", GameCode.Instance.FieldNames("Verse.AI.JobDriver"));
        }

        [RimWorldFact]
        public void The_fishing_steps_still_have_the_names_the_mod_looks_for()
        {
            var code = GameCode.Instance;
            // The wait step comes from Toils_General.WaitWith, which names its toil "WaitWith".
            Assert.Contains("WaitWith", code.StringsIn("Verse.AI.Toils_General", "WaitWith"));
            Assert.Contains("CompleteFishingToil", code.StringsIn(FishDriver, "CompleteFishingToil"));

            // And the fishing job still uses both.
            var calls = code.CallsInTypeAndNested(FishDriver);
            Assert.Contains("Toils_General::WaitWith", calls);
            Assert.Contains("JobDriver_Fish::CompleteFishingToil", calls);
        }

        [RimWorldFact]
        public void Waiting_for_a_bite_still_stops_the_colonist_moving_first()
        {
            // The "started fishing" notification ignores colonists who are moving. If the wait step
            // didn't stop them, the notification might never appear. The step does its work in
            // lambdas, which the compiler names after the method they're in: "<WaitWith>b__...".
            Assert.Contains(GameCode.Instance.MethodsInTypeAndNested("Verse.AI.Toils_General"),
                m => m.Name.StartsWith("<WaitWith>", StringComparison.Ordinal) && m.Calls.Contains("Pawn_PathFollower::StopDead"));
        }

        /// <summary>
        /// The preview rolls the catch under a seed by calling these two functions in this order.
        /// Landing runs the game's own step under the same seed, so the game must call them in
        /// the same order, with no other randomness before them, or the picture won't match.
        /// </summary>
        [RimWorldFact]
        public void The_catch_step_rolls_bad_outcomes_then_the_catch_with_no_randomness_first()
        {
            var catchStep = GameCode.Instance.MethodsInTypeAndNested(FishDriver)
                .Select(m => m.Calls)
                .Where(calls => calls.Contains("FishingUtility::GetCatchesFor"))
                .ToList();

            var calls = Assert.Single(catchStep);
            int negative = calls.IndexOf("FishingUtility::GetNegativeFishingOutcomes");
            int catches = calls.IndexOf("FishingUtility::GetCatchesFor");
            Assert.True(negative >= 0 && negative < catches, "Expected GetNegativeFishingOutcomes before GetCatchesFor.");
            Assert.DoesNotContain(calls.Take(negative), call => call.StartsWith("Rand::", StringComparison.Ordinal));
        }

        [RimWorldFact]
        public void Waiting_for_a_bite_still_teaches_0_025_Animals_XP_per_tick()
        {
            // FishingJob.XpGainedSoFar uses this to show what the trip taught before the game.
            Assert.Contains(GameCode.Instance.MethodsInTypeAndNested(FishDriver),
                m => m.FloatConstants.Contains(0.025f) && m.Calls.Any(c => c.EndsWith("::Learn", StringComparison.Ordinal)));
        }

        [RimWorldFact]
        public void Odyssey_still_defines_the_fishing_work_giver_the_mod_patches()
        {
            // Patches/WorkGiver_Fish.xml replaces this def's giverClass with a subclass.
            string defs = Path.Combine(GameInstall.Dir, "Data", "Odyssey", "Defs");
            var fish = Directory.EnumerateFiles(defs, "*.xml", SearchOption.AllDirectories)
                .SelectMany(f => XDocument.Load(f).Descendants("WorkGiverDef"))
                .SingleOrDefault(d => d.Element("defName")?.Value == "Fish");

            Assert.NotNull(fish);
            Assert.Equal("WorkGiver_Fish", fish.Element("giverClass")?.Value);
        }

        [RimWorldTheory]
        [InlineData("UI/Designators/ZoneCreate_Fishing")] // the minigame button's icon
        [InlineData("Things/Item/Fish/Marlin/Marlin_a")] // the mod icon (About.xml modIconPath)
        public void The_pictures_the_mod_borrows_from_the_game_still_exist(string texturePath)
        {
            string prefix = "Textures/" + texturePath + ".";
            bool found = Directory.EnumerateFiles(Path.Combine(GameInstall.Dir, "Data"), "Assets.zip", SearchOption.AllDirectories)
                .Any(pack =>
                {
                    using var zip = ZipFile.OpenRead(pack);
                    return zip.Entries.Any(e => e.FullName.StartsWith(prefix, StringComparison.Ordinal));
                });
            Assert.True(found, $"No texture at {texturePath} in the game's asset packs.");
        }

        /// <summary>RimWorld ignores a translation folder whose name it doesn't recognize.</summary>
        [RimWorldFact]
        public void Translation_folders_are_named_like_the_games_languages()
        {
            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (string entry in Directory.EnumerateFileSystemEntries(Path.Combine(GameInstall.Dir, "Data", "Core", "Languages")))
            {
                string name = Path.GetFileName(entry);
                if (name.EndsWith(".tar", StringComparison.OrdinalIgnoreCase))
                {
                    name = name[..^4];
                }
                known.Add(name);
                // The game also accepts the short form: "French" for "French (Français)".
                int paren = name.IndexOf(" (", StringComparison.Ordinal);
                if (paren > 0)
                {
                    known.Add(name[..paren]);
                }
            }

            var unknown = ModText.Translations().Where(lang => !known.Contains(lang)).ToList();
            Assert.True(unknown.Count == 0, "RimWorld won't recognize: " + string.Join(", ", unknown));
        }
    }
}
