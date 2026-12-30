using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace GoGoTownMods.StyleCheck.Rules;

/// <summary>
/// Checks how a mod sorts its files into folders.
/// </summary>
internal sealed class FolderRule
{
    /// <summary>
    /// The most C# files a mod can have without sorting them into folders.
    /// </summary>
    private const int MaxUnsorted = 5;

    /// <summary>
    /// Finds files and folders that are in the wrong place.
    /// </summary>
    /// <param name="mod">The mod to check.</param>
    public IEnumerable<Problem> Check(ModSource mod)
    {
        string core = Path.Combine(
            mod.Folder,
            "Core"
        );
        if (Directory.Exists(core))
        {
            foreach (string folder in Directory.EnumerateDirectories(core).Select(Path.GetFileName).Order())
            {
                string twin = Path.Combine(
                    mod.Folder,
                    folder
                );
                if (ModSource.CodeIn(
                    twin,
                    true
                ).Any())
                {
                    yield return new Problem(
                        mod.NameOf(twin),
                        0,
                        $"the same topic is in Core/{folder}; move this folder to Adapters/{folder}"
                    );
                }
            }
        }

        if (ModSource.CodeIn(
            mod.Folder,
            true
        ).Count() <= MaxUnsorted)
        {
            yield break;
        }

        foreach (string file in ModSource.CodeIn(
            mod.Folder,
            false
        ).Where(file => Path.GetFileName(file) != "Plugin.cs"))
        {
            yield return new Problem(
                mod.NameOf(file),
                0,
                "only Plugin.cs belongs in the mod's root; move this to Core/ or Adapters/"
            );
        }
    }
}
