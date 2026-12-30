using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GoGoTownMods.StyleCheck.Rules;

namespace GoGoTownMods.StyleCheck;

/// <summary>
/// Checks one mod against the style rules that dotnet format doesn't know.
/// </summary>
internal static class Program
{
    /// <summary>
    /// The rules for single files, in the order they are checked and fixed.
    /// </summary>
    private static readonly FileRule[] FileRules =
    {
        new OnePerLineRule(),
        new OrderRule(),
        new SpacingRule(),
        new CommentRule(),
        new TextRule(),
    };

    /// <summary>
    /// Checks the mod named on the command line. Returns 1 when a mod that opted in breaks a rule, 2 when the call is
    /// wrong, and otherwise 0.
    /// </summary>
    /// <param name="args">
    /// The mod's name or folder, --fix to correct layout and spacing in a mod that opted in, and --list to print every problem of
    /// one that did not.
    /// </param>
    private static int Main(string[] args)
    {
        string name = args.FirstOrDefault(arg => !arg.StartsWith('-'));
        string folder = name == null ? null : FindMod(name);
        if (folder == null)
        {
            Console.WriteLine("Usage, from inside the repo: dotnet run --project tools/StyleCheck -- <ModName or folder> [--fix] [--list]");
            return 2;
        }

        var mod = new ModSource(folder);
        if (args.Contains("--fix"))
        {
            Fix(mod);
            mod = new ModSource(folder);
        }

        return Report(
            mod,
            args.Contains("--list")
        );
    }

    /// <summary>
    /// Corrects every file of a mod as far as the rules it follows can.
    /// </summary>
    /// <param name="mod">The mod to correct.</param>
    private static void Fix(ModSource mod)
    {
        foreach (SourceFile file in mod.Files)
        {
            string text = file.Text;
            foreach (FileRule rule in FileRules.Where(rule => mod.Follows(rule.Setting)))
            {
                text = rule.Fix(file.With(text));
            }

            if (file.Save(text))
            {
                Console.WriteLine($"fixed {file.Name}");
            }
        }
    }

    /// <summary>
    /// Prints what is wrong with a mod, and returns the exit code.
    /// </summary>
    /// <param name="mod">The mod to check.</param>
    /// <param name="listAll">True to also print the problems with rules the mod doesn't follow yet.</param>
    private static int Report(
        ModSource mod,
        bool listAll
    )
    {
        int found = 0;
        int broken = 0;
        foreach (IGrouping<string, FileRule> rules in FileRules.GroupBy(rule => rule.Setting))
        {
            IEnumerable<Problem> all = mod.Files.SelectMany(file => rules
                .Where(rule => rule.AppliesTo(file))
                .SelectMany(rule => rule.Check(file)));
            Problem[] problems = rules.Key == ModSource.StyleSetting
                ? all.Concat(new FolderRule().Check(mod)).ToArray()
                : all.ToArray();
            found += problems.Length;
            bool isFollowed = mod.Follows(rules.Key);
            if (isFollowed || listAll)
            {
                foreach (Problem problem in problems)
                {
                    Console.WriteLine(problem);
                }
            }

            if (isFollowed)
            {
                broken += problems.Length;
            }
            else if (problems.Length > 0)
            {
                Console.WriteLine($"{mod.Name}: {problems.Length} places don't follow the rules of {rules.Key} yet (--list shows them). Not enforced until its csproj sets <{rules.Key}>true</{rules.Key}>.");
            }
        }

        if (broken > 0)
        {
            Console.WriteLine($"{mod.Name}: {broken} style problems.");
            return 1;
        }

        if (found == 0)
        {
            Console.WriteLine($"{mod.Name}: style check clean.");
        }

        return 0;
    }

    /// <summary>
    /// Finds the folder of a mod, or returns null when there is no such mod.
    /// </summary>
    /// <param name="name">The mod's name, or its folder, which can be outside the repo.</param>
    private static string FindMod(string name)
    {
        if (Directory.Exists(name))
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(name));
        }

        string root = FindRoot();
        string folder = root == null ? null : Path.Combine(
            root,
            ModSource.FolderPrefix + name
        );
        return Directory.Exists(folder) ? folder : null;
    }

    /// <summary>
    /// Finds the repo's root folder above the current one, or returns null outside the repo.
    /// </summary>
    private static string FindRoot()
    {
        for (var folder = new DirectoryInfo(Directory.GetCurrentDirectory()); folder != null; folder = folder.Parent)
        {
            if (Directory.Exists(Path.Combine(
                folder.FullName,
                "shared"
            )) && File.Exists(Path.Combine(
                folder.FullName,
                ".editorconfig"
            )))
            {
                return folder.FullName;
            }
        }

        return null;
    }
}
