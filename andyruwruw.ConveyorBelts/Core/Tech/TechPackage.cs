using System.Collections.Generic;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// A package in the Tech app that unlocks pieces.
/// </summary>
public sealed class TechPackage
{
    /// <summary>
    /// Creates the description of a package.
    /// </summary>
    /// <param name="key">Its name in saves and in the config file.</param>
    /// <param name="tier">Number of its EGO tier, from 0.</param>
    /// <param name="cost">Its price in EGO, and the price of the first purchase of more pieces.</param>
    /// <param name="increase">How much EGO each further purchase of more pieces adds to the price.</param>
    /// <param name="name">Its title in the Tech app.</param>
    /// <param name="description">Its text in the Tech app.</param>
    /// <param name="unlocks">The pieces it unlocks.</param>
    public TechPackage(
        string key,
        int tier,
        int cost,
        int increase,
        string name,
        string description,
        params BeltKind[] unlocks
    )
    {
        Key = key;
        Tier = tier;
        Cost = cost;
        Increase = increase;
        Name = name;
        Description = description;
        Unlocks = unlocks;
    }

    /// <summary>
    /// Its name in saves and in the config file. Never change it, or towns lose what they bought.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Its title in the Tech app.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Number of its EGO tier. A town starts with tier 0.
    /// </summary>
    public int Tier { get; }

    /// <summary>
    /// Its price in EGO, and the price of the first purchase of more of one of its pieces.
    /// </summary>
    public int Cost { get; }

    /// <summary>
    /// How much EGO each further purchase of the same piece adds to the price, up to
    /// <see cref="TechPlan.MaxMultiple"/> times the first one.
    /// </summary>
    public int Increase { get; }

    /// <summary>
    /// Its text in the Tech app.
    /// </summary>
    public string Description { get; }

    /// <summary>
    /// The pieces it unlocks.
    /// </summary>
    public IReadOnlyList<BeltKind> Unlocks { get; }
}
