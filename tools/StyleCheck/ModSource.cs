using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace GoGoTownMods.StyleCheck;

/// <summary>
/// The source of one mod and its tests.
/// </summary>
internal sealed class ModSource
{
    /// <summary>
    /// The csproj setting that makes a mod follow the repo style.
    /// </summary>
    public const string StyleSetting = "StrictStyle";

    /// <summary>
    /// How the folder of every mod starts.
    /// </summary>
    public const string FolderPrefix = "andyruwruw.";

    /// <summary>
    /// The folder that all mods are in.
    /// </summary>
    private readonly string _root;

    /// <summary>
    /// The names of all settings that are true in the mod's csproj.
    /// </summary>
    private readonly HashSet<string> _settings;

    /// <summary>
    /// Reads all C# files of a mod and its tests.
    /// </summary>
    /// <param name="folder">The mod's folder on disk, whose name is the mod's name with the prefix.</param>
    public ModSource(string folder)
    {
        _root = Path.GetDirectoryName(folder);
        Name = Path.GetFileName(folder).Replace(
            FolderPrefix,
            string.Empty
        );
        Folder = folder;
        Files = Read(
            Folder,
            false
        ).Concat(TestFolders(Folder).SelectMany(tests => Read(
            tests,
            true
        ))).ToArray();
        _settings = ReadSettings(Path.Combine(
            Folder,
            Name + ".csproj"
        ));
    }

    /// <summary>
    /// Lists the C# files directly in a folder.
    /// </summary>
    /// <param name="folder">The folder on disk.</param>
    /// <param name="deep">True to include all folders below it, except build output and tests.</param>
    public static IEnumerable<string> CodeIn(
        string folder,
        bool deep
    )
    {
        if (!Directory.Exists(folder))
        {
            return Array.Empty<string>();
        }

        return Directory.EnumerateFiles(
            folder,
            "*.cs",
            deep ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly
        ).Where(path => !Path.GetRelativePath(
            folder,
            path
        ).Split(
            '/',
            '\\'
        ).Any(part => part is "bin" or "obj" || IsTestFolder(part))).OrderBy(
            path => path,
            StringComparer.Ordinal
        );
    }

    /// <summary>
    /// Finds the folders with a mod's tests: Tests, and Tests.Something for a second project.
    /// </summary>
    /// <param name="folder">The mod's folder on disk.</param>
    private static IEnumerable<string> TestFolders(string folder)
    {
        return Directory.Exists(folder)
            ? Directory.EnumerateDirectories(folder).Where(path => IsTestFolder(Path.GetFileName(path))).Order()
            : Array.Empty<string>();
    }

    /// <summary>
    /// True for the name of a folder with tests.
    /// </summary>
    /// <param name="name">The folder's name.</param>
    private static bool IsTestFolder(string name)
    {
        return name == "Tests" || name.StartsWith("Tests.");
    }

    /// <summary>
    /// Reads the names of all settings that are true in a project file, none when there is no such file.
    /// </summary>
    /// <param name="project">The project file's path.</param>
    private static HashSet<string> ReadSettings(string project)
    {
        return File.Exists(project)
            ? XDocument.Load(project)
                .Descendants()
                .Where(element => element.Value.Trim() == "true")
                .Select(element => element.Name.LocalName)
                .ToHashSet()
            : new HashSet<string>();
    }

    /// <summary>
    /// The mod's name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The mod's folder on disk.
    /// </summary>
    public string Folder { get; }

    /// <summary>
    /// The C# files of the mod and its tests.
    /// </summary>
    public IReadOnlyList<SourceFile> Files { get; }

    /// <summary>
    /// True when the mod's csproj turns a setting on, so breaking its rules fails the lint.
    /// </summary>
    /// <param name="setting">The name of the setting.</param>
    public bool Follows(string setting)
    {
        return _settings.Contains(setting);
    }

    /// <summary>
    /// Returns a path from the folder that all mods are in, with forward slashes.
    /// </summary>
    /// <param name="path">The path on disk.</param>
    public string NameOf(string path)
    {
        return Path.GetRelativePath(
            _root,
            path
        ).Replace(
            '\\',
            '/'
        );
    }

    /// <summary>
    /// Reads all C# files below a folder.
    /// </summary>
    /// <param name="folder">The folder on disk.</param>
    /// <param name="isTest">True when the folder holds the mod's tests.</param>
    private IEnumerable<SourceFile> Read(
        string folder,
        bool isTest
    )
    {
        return CodeIn(
            folder,
            true
        ).Select(path => new SourceFile(
            path,
            NameOf(path),
            isTest
        ));
    }
}
