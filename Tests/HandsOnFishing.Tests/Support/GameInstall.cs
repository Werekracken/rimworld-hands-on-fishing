using System;
using System.IO;
using Xunit;

namespace HandsOnFishing.Tests
{
    /// <summary>Where RimWorld is installed, if it is.</summary>
    internal static class GameInstall
    {
        private const string DefaultDir = @"C:\Program Files (x86)\Steam\steamapps\common\RimWorld";

        public static string Dir { get; } = Environment.GetEnvironmentVariable("RIMWORLD_DIR") is { Length: > 0 } dir ? dir : DefaultDir;

        public static string GameAssembly => Path.Combine(Dir, "Assembly-CSharp.dll");

        public static bool Found => File.Exists(GameAssembly) && Directory.Exists(Path.Combine(Dir, "Data", "Odyssey"));

        public const string SkipReason = "RimWorld with Odyssey isn't installed here. Set RIMWORLD_DIR to run the integration tests.";
    }

    /// <summary>A test that needs RimWorld installed, and is skipped where it isn't.</summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RimWorldFactAttribute : FactAttribute
    {
        public RimWorldFactAttribute()
        {
            if (!GameInstall.Found)
            {
                Skip = GameInstall.SkipReason;
            }
        }
    }

    /// <summary>A theory that needs RimWorld installed, and is skipped where it isn't.</summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RimWorldTheoryAttribute : TheoryAttribute
    {
        public RimWorldTheoryAttribute()
        {
            if (!GameInstall.Found)
            {
                Skip = GameInstall.SkipReason;
            }
        }
    }

    /// <summary>The repo's root folder: the one with About/About.xml.</summary>
    internal static class RepoRoot
    {
        public static string Path { get; } = Find();

        private static string Find()
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                if (File.Exists(System.IO.Path.Combine(dir.FullName, "About", "About.xml")))
                {
                    return dir.FullName;
                }
            }
            throw new InvalidOperationException("Couldn't find the repo root (the folder with About/About.xml).");
        }
    }
}
