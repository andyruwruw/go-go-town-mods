using System;
using System.Text.Json.Nodes;

namespace GoGoTownMods.SaveData;

/// <summary>
/// Options for a mod's typed saved data: its version, how to upgrade older data, and the starting value. Pass them to
/// <c>SaveDataApi.Open</c>.
/// </summary>
public sealed class SaveDataOptions<T>
{
    /// <summary>
    /// The version of your data's shape. Only raise it together with an <see cref="Upgrade"/>.
    ///
    /// Data that was not stored by SaveData is version 0.
    /// </summary>
    /// <value>
    /// 1 or higher. Defaults to <c>1</c>.
    /// </value>
    public int Version { get; set; } = 1;

    /// <summary>
    /// Converts data stored with a lower <see cref="Version"/>, for when you rename or restructure members. It receives
    /// that version and the stored JSON, and returns JSON in the current shape.
    ///
    /// To add a member, you don't need this or a new version: add it to your class, and towns saved before that get
    /// the value the class gives it.
    /// </summary>
    /// <value>
    /// Defaults to <c>null</c>, which reads older data as it is.
    /// </value>
    public Func<int, JsonNode, JsonNode> Upgrade { get; set; }

    /// <summary>
    /// Makes the starting value for a town without stored data.
    /// </summary>
    /// <value>
    /// Defaults to <c>null</c>, which makes a new, empty <typeparamref name="T"/>.
    /// </value>
    public Func<T> CreateDefault { get; set; }
}
