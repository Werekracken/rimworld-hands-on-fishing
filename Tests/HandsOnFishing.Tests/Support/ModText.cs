using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace HandsOnFishing.Tests
{
    /// <summary>Reads the mod's text and defs from the repo.</summary>
    internal static class ModText
    {
        public const string SourceLanguage = "English";

        private static readonly string LanguagesDir = Path.Combine(RepoRoot.Path, "Languages");

        /// <summary>The translation folders under Languages/, not counting English.</summary>
        public static IEnumerable<string> Translations()
        {
            return Directory.Exists(LanguagesDir)
                ? Directory.EnumerateDirectories(LanguagesDir).Select(Path.GetFileName).Where(name => name != SourceLanguage).OrderBy(n => n)
                : Enumerable.Empty<string>();
        }

        /// <summary>Keyed text for a language: key to text. Empty if it has none.</summary>
        public static Dictionary<string, string> Keyed(string language)
        {
            string dir = Path.Combine(LanguagesDir, language, "Keyed");
            var result = new Dictionary<string, string>();
            if (!Directory.Exists(dir))
            {
                return result;
            }
            foreach (string file in Directory.EnumerateFiles(dir, "*.xml"))
            {
                foreach (var element in XDocument.Load(file).Root.Elements())
                {
                    result[element.Name.LocalName] = element.Value;
                }
            }
            return result;
        }

        /// <summary>DefInjected entries for a language, as (def type folder, entry name).</summary>
        public static IEnumerable<(string DefType, string Entry)> DefInjected(string language)
        {
            string dir = Path.Combine(LanguagesDir, language, "DefInjected");
            if (!Directory.Exists(dir))
            {
                return Enumerable.Empty<(string, string)>();
            }
            return Directory.EnumerateFiles(dir, "*.xml", SearchOption.AllDirectories)
                .SelectMany(file => XDocument.Load(file).Root.Elements()
                    .Select(e => (Path.GetFileName(Path.GetDirectoryName(file)), e.Name.LocalName)));
        }

        /// <summary>Every def the mod defines, as (def type, defName).</summary>
        public static HashSet<(string DefType, string DefName)> Defs()
        {
            return Directory.EnumerateFiles(Path.Combine(RepoRoot.Path, "Defs"), "*.xml", SearchOption.AllDirectories)
                .SelectMany(f => XDocument.Load(f).Root.Elements())
                .Where(def => def.Element("defName") != null)
                .Select(def => (def.Name.LocalName, def.Element("defName").Value))
                .ToHashSet();
        }

        /// <summary>
        /// The arguments a text uses, such as "0" for {0} and "PAWN" for {PAWN_nameDef} or
        /// {PAWN_pronoun}. RimWorld lets a translation use any form of an argument, so only the
        /// argument name before the first underscore matters.
        /// </summary>
        public static HashSet<string> Arguments(string text)
        {
            return Regex.Matches(text, @"\{([A-Za-z0-9]+)[^}]*\}")
                .Select(m => m.Groups[1].Value)
                .ToHashSet(StringComparer.Ordinal);
        }
    }
}
