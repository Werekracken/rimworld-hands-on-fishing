using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace HandsOnFishing.Tests
{
    /// <summary>
    /// Checks the mod's XML and text against its code, without RimWorld. These catch mistakes
    /// that otherwise only show up in-game: a broken XML file, or a text key that's missing
    /// (the player sees the raw key) or left over.
    /// </summary>
    public class ModContentTests
    {
        // Keys passed to Scribe for saving, which look like text keys but aren't.
        private static readonly HashSet<string> SaveKeys = new() { "HOF_fishingCooldownUntilTick", "HOF_notifiedJobId" };

        private static readonly string Root = RepoRoot.Path;

        public static IEnumerable<object[]> XmlFiles()
        {
            return new[] { "About", "Defs", "Patches", "Languages" }
                .Select(dir => Path.Combine(Root, dir))
                .Where(Directory.Exists)
                .SelectMany(dir => Directory.EnumerateFiles(dir, "*.xml", SearchOption.AllDirectories))
                .Select(path => new object[] { Path.GetRelativePath(Root, path) });
        }

        [Theory]
        [MemberData(nameof(XmlFiles))]
        public void Every_xml_file_is_well_formed(string relativePath)
        {
            XDocument.Load(Path.Combine(Root, relativePath));
        }

        // English is the source language: the reference for every translation, and what the

        // game shows for any text a translation leaves out. So these two check English only.

        [Fact]
        public void Every_text_key_the_code_uses_exists_in_English()
        {
            var missing = KeysUsedInCode().Except(EnglishKeys()).OrderBy(k => k).ToList();
            Assert.True(missing.Count == 0, "Missing from Languages/English: " + string.Join(", ", missing));
        }

        [Fact]
        public void Every_English_text_key_is_used_by_the_code()
        {
            var unused = EnglishKeys().Except(KeysUsedInCode()).OrderBy(k => k).ToList();
            Assert.True(unused.Count == 0, "Not used by the code: " + string.Join(", ", unused));
        }

        [Fact]
        public void About_xml_declares_the_essentials()
        {
            var about = XDocument.Load(Path.Combine(Root, "About", "About.xml")).Root;

            Assert.Equal("Werekracken.HandsOnFishing", about.Element("packageId")?.Value);
            Assert.Contains("1.7", about.Element("supportedVersions").Elements("li").Select(e => e.Value));
            Assert.Contains("Ludeon.RimWorld.Odyssey",
                about.Element("modDependencies").Elements("li").Select(e => e.Element("packageId")?.Value));
            Assert.Contains("Ludeon.RimWorld.Odyssey", about.Element("loadAfter").Elements("li").Select(e => e.Value));
            Assert.False(string.IsNullOrWhiteSpace(about.Element("modIconPath")?.Value));
        }

        [Fact]
        public void The_mod_icon_is_the_one_the_integration_tests_check()
        {
            string icon = XDocument.Load(Path.Combine(Root, "About", "About.xml")).Root.Element("modIconPath")?.Value;
            Assert.Equal("Things/Item/Fish/Marlin/Marlin_a", icon);
        }


        [Fact]
        public void The_work_giver_patch_names_a_class_that_exists()
        {
            var patch = XDocument.Load(Path.Combine(Root, "Patches", "WorkGiver_Fish.xml"));
            string giverClass = patch.Descendants("giverClass").Single().Value;
            string className = giverClass.Split('.').Last();

            Assert.StartsWith("HandsOnFishing.", giverClass);
            Assert.Contains(SourceFiles(), file => Regex.IsMatch(File.ReadAllText(file), $@"\bclass\s+{className}\b"));
        }

        private static IEnumerable<string> SourceFiles()
        {
            return Directory.EnumerateFiles(Path.Combine(Root, "Source", "HandsOnFishing"), "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
        }

        private static HashSet<string> KeysUsedInCode()
        {
            var keys = SourceFiles()
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), "\"(HOF_[A-Za-z0-9_]+)\"").Select(m => m.Groups[1].Value))
                .ToHashSet();
            keys.ExceptWith(SaveKeys);
            // Def names used from C# through [DefOf] are defs, not text.
            keys.ExceptWith(DefNames());
            return keys;
        }

        private static HashSet<string> EnglishKeys() => ModText.Keyed(ModText.SourceLanguage).Keys.ToHashSet();

        private static HashSet<string> DefNames() => ModText.Defs().Select(d => d.DefName).ToHashSet();
    }
}
