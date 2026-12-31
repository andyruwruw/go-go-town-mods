using System;
using System.Collections.Generic;
using Core.TechTree;
using Core.TechTree.Package;
using Core.Utils;
using GoGoTownMods.CustomPlaceables.Props;

namespace GoGoTownMods.CustomPlaceables.Tech;

/// <summary>
/// A package a mod registered, and which props are in it.
/// </summary>
internal sealed class TechListing
{
    /// <summary>
    /// Makes the package.
    /// </summary>
    private readonly Func<TechTreeSO.Package> _create;

    /// <summary>
    /// Creates the listing of a package that was not made yet.
    /// </summary>
    /// <param name="key">The name towns remember it by.</param>
    /// <param name="tier">The tier it is in, from 1.</param>
    /// <param name="create">Makes the package.</param>
    public TechListing(
        string key,
        int tier,
        Func<TechTreeSO.Package> create
    )
    {
        Key = key;
        Tier = tier;
        _create = create;
    }

    /// <summary>
    /// The mod's GUID, a slash, and the package's ID. Towns remember the package by it.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// The tier it is in, from 1.
    /// </summary>
    public int Tier { get; }

    /// <summary>
    /// The package, or null until it was made.
    /// </summary>
    public TechTreeSO.Package Package { get; private set; }

    /// <summary>
    /// The package's ID as text, which can be compared with others.
    /// </summary>
    public string IdText { get; private set; }

    /// <summary>
    /// The props in it.
    /// </summary>
    public Dictionary<RegisteredProp, PackageContents_Prop> Unlocks { get; } = new();

    /// <summary>
    /// Whether the running town has bought it.
    /// </summary>
    public bool IsBought { get; set; }

    /// <summary>
    /// Has the mod make the package, and finds out which props are in it.
    /// </summary>
    /// <param name="id">The ID the package gets.</param>
    /// <param name="find">Finds what a mod registered by the game's contents, or returns null.</param>
    public void Create(
        UID id,
        Func<PackageContents_Prop, RegisteredProp> find
    )
    {
        TechTreeSO.Package package = _create();
        for (int i = 0; i < package.Contents.Count; i++)
        {
            PackageContents_Prop contents = package.Contents[i].TryCast<PackageContents_Prop>();
            if (contents != null && contents.m_item == null)
            {
                // The prop could not be added to the game, which the log says already.
                continue;
            }

            RegisteredProp prop = contents == null ? null : find(contents);
            if (prop == null)
            {
                throw new ArgumentException("its Contents can only be PackageContents_Prop with props from RegisterProp");
            }

            Unlocks[prop] = contents;
        }

        package.m_id = id;
        IdText = id.ToString();
        Package = package;
    }
}
