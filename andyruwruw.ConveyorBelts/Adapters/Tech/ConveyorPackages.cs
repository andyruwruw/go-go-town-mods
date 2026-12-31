using System;
using System.Collections.Generic;
using Core.TechTree;
using Core.TechTree.Package;
using GoGoTownMods.ConveyorBelts.Core;
using GoGoTownMods.CustomPlaceables;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// The packages in the Tech app that unlock the pieces, and their EGO prices.
/// </summary>
public sealed class ConveyorPackages
{
    /// <summary>
    /// The pieces the packages unlock.
    /// </summary>
    private readonly ConveyorPieces _pieces;

    /// <summary>
    /// Returns the EGO price of a package in percent of the usual one.
    /// </summary>
    private readonly Func<TechPackage, int> _percent;

    /// <summary>
    /// The packages as the game knows them.
    /// </summary>
    private readonly Dictionary<TechPackage, TechTreeSO.Package> _packages = new();

    /// <summary>
    /// The settings that the current prices were made with.
    /// </summary>
    private readonly Dictionary<TechPackage, int> _percents = new();

    /// <summary>
    /// Creates the packages. Call <see cref="Register"/> to add them to the game.
    /// </summary>
    /// <param name="pieces">The pieces the packages unlock.</param>
    /// <param name="percent">Returns the price of a package in percent of the usual one.</param>
    public ConveyorPackages(
        ConveyorPieces pieces,
        Func<TechPackage, int> percent
    )
    {
        _pieces = pieces;
        _percent = percent;
    }

    /// <summary>
    /// Adds the packages to the game. Call this once while the plugin loads.
    /// </summary>
    public void Register()
    {
        foreach (TechPackage package in TechPlan.Packages)
        {
            CustomPlaceablesApi.RegisterPackage(
                PluginInfo.Guid,
                package.Key,
                package.Tier + 1,
                () => Create(package)
            );
        }
    }

    /// <summary>
    /// Gives the packages and what more of their pieces cost the prices from the settings.
    /// </summary>
    public void UpdatePrices()
    {
        foreach (TechPackage plan in TechPlan.Packages)
        {
            int percent = _percent(plan);
            if (_percents.TryGetValue(
                plan,
                out int before
            ) && before == percent)
            {
                continue;
            }

            _percents[plan] = percent;
            OfferMore(
                plan,
                percent
            );
            if (_packages.TryGetValue(
                plan,
                out TechTreeSO.Package package
            ))
            {
                package.EGOCost = TechPlan.Scale(
                    plan.Cost,
                    percent
                );
            }
        }
    }

    /// <summary>
    /// Lets players buy more of what is in a package.
    /// </summary>
    /// <param name="plan">The description of the package.</param>
    /// <param name="percent">The player's setting.</param>
    private void OfferMore(
        TechPackage plan,
        int percent
    )
    {
        int cost = TechPlan.Scale(
            plan.Cost,
            percent
        );
        foreach (BeltKind kind in plan.Unlocks)
        {
            CustomPlaceablesApi.SetRebuy(
                _pieces.PropOf(kind),
                TechPlan.Amount(kind),
                cost,
                TechPlan.Scale(
                    plan.Increase,
                    percent
                ),
                cost * TechPlan.MaxMultiple
            );
        }
    }

    /// <summary>
    /// Makes a package.
    /// </summary>
    /// <param name="plan">The description of the package.</param>
    private TechTreeSO.Package Create(TechPackage plan)
    {
        var contents = new Il2CppSystem.Collections.Generic.List<PackageContents>();
        foreach (BeltKind kind in plan.Unlocks)
        {
            contents.Add(new PackageContents_Prop
            {
                m_item = _pieces.TypeOf(kind),
                m_quantity = TechPlan.Amount(kind),
            });
        }

        var package = new TechTreeSO.Package
        {
            Name = CustomPlaceablesApi.Text(plan.Name),
            Description = CustomPlaceablesApi.Text(plan.Description),
            Icon = PieceIcon.Create(
                plan.Unlocks[0],
                0
            ),
            EGOCost = TechPlan.Scale(
                plan.Cost,
                _percent(plan)
            ),
            Contents = contents,
        };
        _packages[plan] = package;
        return package;
    }
}
