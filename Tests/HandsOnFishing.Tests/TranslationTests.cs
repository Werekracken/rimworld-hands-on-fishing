using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace HandsOnFishing.Tests
{
    /// <summary>
    /// Checks every translation under Languages/ against English, the source language.
    /// A translation may be incomplete: RimWorld shows English for any missing text, so missing
    /// keys aren't failures. These catch what would show up broken in the game instead: keys
    /// that no longer exist (renamed or misspelled), arguments the game can't fill in, and
    /// translated defs that the mod doesn't have. With no translations yet, they pass trivially.
    /// </summary>
    public class TranslationTests
    {
        [Fact]
        public void Translations_only_use_keys_that_exist_in_English()
        {
            var english = ModText.Keyed(ModText.SourceLanguage);
            var problems = ModText.Translations()
                .SelectMany(lang => ModText.Keyed(lang).Keys.Where(key => !english.ContainsKey(key)).Select(key => $"{lang}: {key}"))
                .ToList();

            Assert.True(problems.Count == 0, "Not in English (renamed or misspelled?): " + string.Join(", ", problems));
        }

        [Fact]
        public void Translations_only_use_arguments_the_English_text_has()
        {
            var english = ModText.Keyed(ModText.SourceLanguage);
            var problems = new List<string>();
            foreach (string lang in ModText.Translations())
            {
                foreach (var (key, text) in ModText.Keyed(lang))
                {
                    if (!english.TryGetValue(key, out string source))
                    {
                        continue; // reported by the test above
                    }
                    var unknown = ModText.Arguments(text).Except(ModText.Arguments(source)).ToList();
                    if (unknown.Count > 0)
                    {
                        problems.Add($"{lang}: {key} uses {string.Join(", ", unknown.Select(a => "{" + a + "}"))}");
                    }
                }
            }

            Assert.True(problems.Count == 0, "Arguments the game won't fill in: " + string.Join("; ", problems));
        }

        [Fact]
        public void Translations_keep_every_number_argument()
        {
            // Dropping {PAWN} is a style choice; dropping {0} loses a number the player needs.
            var english = ModText.Keyed(ModText.SourceLanguage);
            var problems = new List<string>();
            foreach (string lang in ModText.Translations())
            {
                foreach (var (key, text) in ModText.Keyed(lang))
                {
                    if (english.TryGetValue(key, out string source))
                    {
                        var dropped = ModText.Arguments(source).Where(a => char.IsDigit(a[0])).Except(ModText.Arguments(text)).ToList();
                        if (dropped.Count > 0)
                        {
                            problems.Add($"{lang}: {key} is missing {string.Join(", ", dropped.Select(a => "{" + a + "}"))}");
                        }
                    }
                }
            }

            Assert.True(problems.Count == 0, string.Join("; ", problems));
        }

        [Fact]
        public void Translated_defs_name_defs_the_mod_defines()
        {
            var defs = ModText.Defs();
            var problems = ModText.Translations()
                .SelectMany(lang => ModText.DefInjected(lang)
                    .Where(entry => !defs.Contains((entry.DefType, entry.Entry.Split('.')[0])))
                    .Select(entry => $"{lang}: {entry.DefType}/{entry.Entry}"))
                .ToList();

            Assert.True(problems.Count == 0, "No such def in this mod: " + string.Join(", ", problems));
        }
    }
}
