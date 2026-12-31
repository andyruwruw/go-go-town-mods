using System;
using System.Collections.Generic;
using System.Linq;
using Core.GameData;
using Core.Sandbox;
using Core.TechTree;
using Core.TechTree.Package;
using Core.Utils;
using GoGoTownMods.CustomPlaceables.Assets;
using GoGoTownMods.CustomPlaceables.BuildMenu;
using GoGoTownMods.CustomPlaceables.Core.Saving;
using GoGoTownMods.CustomPlaceables.Core.Tech;
using GoGoTownMods.CustomPlaceables.Props;
using GoGoTownMods.SaveData;
using UnityEngine;

namespace GoGoTownMods.CustomPlaceables.Tech;

/// <summary>
/// Offers mods' packages in the game's tech tree, which the Tech app sells for EGO.
///
/// The game saves the IDs of bought packages, and without the mods it can't resolve them. So <see cref="HoldOut"/>
/// keeps them out of every save, and <see cref="PlaceablesData.Packages"/> remembers them instead.
/// </summary>
internal sealed class TechPackages
{
    /// <summary>
    /// Every prop mods registered.
    /// </summary>
    private readonly IReadOnlyList<RegisteredProp> _props;

    /// <summary>
    /// Makes texts the game's menus can show.
    /// </summary>
    private readonly MenuTexts _texts;

    /// <summary>
    /// All packages of all mods, in the order they were registered.
    /// </summary>
    private readonly List<TechListing> _listings = new();

    /// <summary>
    /// The saved data of the running town, or null for a guest in someone else's.
    /// </summary>
    private PlaceablesData _data;

    /// <summary>
    /// Whether the packages are still to be put into the tech tree of the running town.
    /// </summary>
    private bool _isWaiting;

    /// <summary>
    /// Whether they are in it.
    /// </summary>
    private bool _isInTree;

    /// <summary>
    /// Whether the packages were made, so no more can be registered.
    /// </summary>
    private bool _areMade;

    /// <summary>
    /// Whether the running town is a sandbox town, or null until it is on screen.
    /// </summary>
    private bool? _isSandbox;

    /// <summary>
    /// Creates it without packages.
    /// </summary>
    /// <param name="props">Every prop mods registered.</param>
    /// <param name="texts">Makes texts the game's menus can show.</param>
    public TechPackages(
        IReadOnlyList<RegisteredProp> props,
        MenuTexts texts
    )
    {
        _props = props;
        _texts = texts;
    }

    /// <summary>
    /// The game's tech tree for the town being played.
    /// </summary>
    private static TechTreeSO.Instance Tree => GameDataManager.Instance?.TechTree;

    /// <summary>
    /// Asks the game whether the running town is a sandbox town.
    /// </summary>
    private static bool FindOutIfSandbox()
    {
        bool isSandbox;
        try
        {
            isSandbox = SandboxModeHelper.IsSandboxMode;
        }
        catch (Exception ex)
        {
            // It throws while the town has no story flags. Without a tech tree nothing could ever be unlocked.
            isSandbox = Tree == null;
            Plugin.Logger.LogWarning($"The game doesn't say whether this is a sandbox town. Taking it for {(isSandbox ? "one" : "a normal town")}. {ex.Message}");
        }

        if (isSandbox)
        {
            Plugin.Logger.LogInfo("This is a sandbox town, so everything from mods is unlocked.");
        }

        return isSandbox;
    }

    /// <summary>
    /// Returns the prices of all packages in the tech tree in EGO, by tier.
    /// </summary>
    /// <param name="tiers">The tiers of the tech tree.</param>
    private static List<List<int>> PricesIn(Il2CppSystem.Collections.Generic.List<TechTreeSO.Tier> tiers)
    {
        var prices = new List<List<int>>();
        for (int i = 0; i < tiers.Count; i++)
        {
            var inTier = new List<int>();
            Il2CppSystem.Collections.Generic.List<TechTreeSO.Package> packages = tiers[i].Packages;
            for (int j = 0; j < packages.Count; j++)
            {
                inTier.Add(packages[j].EGOCost);
            }

            prices.Add(inTier);
        }

        return prices;
    }

    /// <summary>
    /// Finds the picture of one of the game's own packages, for packages without one, or null when there is none.
    /// </summary>
    /// <param name="tiers">The tiers of the tech tree.</param>
    private static Sprite FindIcon(Il2CppSystem.Collections.Generic.List<TechTreeSO.Tier> tiers)
    {
        for (int i = 0; i < tiers.Count; i++)
        {
            Il2CppSystem.Collections.Generic.List<TechTreeSO.Package> packages = tiers[i].Packages;
            for (int j = 0; j < packages.Count; j++)
            {
                if (packages[j].Icon != null)
                {
                    return packages[j].Icon;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Whether a package unlocks anything that can be built in the running town.
    /// </summary>
    /// <param name="listing">The package.</param>
    private static bool IsUsable(TechListing listing)
    {
        return listing.Unlocks.Keys.Any(prop => prop.Registration.CanBePlaced);
    }

    /// <summary>
    /// True only when the patch works that keeps the game from applying our packages.
    /// </summary>
    public bool Works { get; set; }

    /// <summary>
    /// Registers a package, or throws when it has no ID, the ID is taken, or it is too late.
    /// </summary>
    /// <param name="modId">The mod's GUID.</param>
    /// <param name="id">The package's ID.</param>
    /// <param name="tier">The tier it is in, from 1.</param>
    /// <param name="create">Makes the package.</param>
    public void Register(
        string modId,
        string id,
        int tier,
        Func<TechTreeSO.Package> create
    )
    {
        string key = $"{modId}/{id}";
        if (string.IsNullOrWhiteSpace(modId) || string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException($"{key}: a package needs your plugin's GUID and an ID that never changes.");
        }

        if (_listings.Any(listing => listing.Key == key))
        {
            throw new ArgumentException($"The package {key} is already registered.");
        }

        if (_areMade)
        {
            throw new InvalidOperationException($"{key}: register it in your plugin's Load.");
        }

        _listings.Add(new TechListing(
            key,
            tier,
            create
        ));
    }

    /// <summary>
    /// Makes all packages, once all props are in the game.
    /// </summary>
    /// <param name="startFor">Called with the name for the pictures of each package before it is made.</param>
    public void Make(Action<string> startFor)
    {
        _areMade = true;
        foreach (TechListing listing in _listings.ToList())
        {
            try
            {
                startFor($"package/{listing.Key}");
                listing.Create(
                    MenuTexts.Id($"package/{listing.Key}"),
                    contents => _props.FirstOrDefault(prop => prop.Type?.Pointer == contents.m_item.Pointer)
                );
                listing.Package.Name = _texts.OrElse(
                    listing.Package.Name,
                    listing.Key
                );
                if (listing.Package.Icon != null)
                {
                    ModAssets.Keep(listing.Package.Icon);
                }
            }
            catch (Exception ex)
            {
                _listings.Remove(listing);
                Plugin.Logger.LogError($"The tech package {listing.Key} could not be made, so its props can be built without it: {ex}");
            }
        }
    }

    /// <summary>
    /// True for a package of a mod.
    /// </summary>
    /// <param name="package">Any package.</param>
    public bool IsOurs(TechTreeSO.Package package)
    {
        return _listings.Any(listing => listing.Package?.Pointer == package.Pointer);
    }

    /// <summary>
    /// Whether the running town has bought a package with a prop. Also true for a prop that is in no package, and in a
    /// sandbox town, which has no tech tree and everything of the game unlocked.
    /// </summary>
    /// <param name="prop">The prop.</param>
    public bool IsUnlocked(RegisteredProp prop)
    {
        List<TechListing> with = _listings.FindAll(listing => listing.Unlocks.ContainsKey(prop));
        return with.Count == 0 || with.Exists(listing => listing.IsBought) || _isSandbox == true;
    }

    /// <summary>
    /// Returns how many of a prop each package gave that the running town has bought. Returns null when packages don't
    /// matter: for a prop that is in none, in a sandbox town, and before the town is on screen.
    /// </summary>
    /// <param name="prop">The prop.</param>
    public IReadOnlyList<int> QuantitiesOf(RegisteredProp prop)
    {
        List<TechListing> with = _listings.FindAll(listing => listing.Unlocks.ContainsKey(prop));
        return with.Count == 0 || _isSandbox != false
            ? null
            : with.Where(listing => listing.IsBought).Select(listing => listing.Unlocks[prop].m_quantity).ToList();
    }

    /// <summary>
    /// Takes over what the town that just started has bought.
    /// </summary>
    /// <param name="data">The town's saved data, or null for a guest, who gets what is bought from the host.</param>
    public void Start(PlaceablesData data)
    {
        _data = data;
        _isSandbox = null;
        _isInTree = false;
        _listings.ForEach(listing => listing.IsBought = data?.Packages.Contains(listing.Key) == true);
        _isWaiting = _listings.Count > 0 && Works && SaveDataApi.CanHoldOut;
        if (_listings.Count > 0 && !_isWaiting)
        {
            Plugin.Logger.LogError("Mods' packages are not in the Tech app, because they can't be kept out of saves with this version of the game. What a town has already bought stays unlocked.");
        }

        if (Tree?.Source?.Tiers != null)
        {
            TakeOutOfTree(Tree.Source.Tiers);
        }
    }

    /// <summary>
    /// Offers the packages once their props can be built, and notices the ones that were bought. Called every frame.
    /// </summary>
    public void Refresh()
    {
        TechTreeSO.Instance tree = Tree;
        _isSandbox ??= FindOutIfSandbox();
        if (tree == null)
        {
            return;
        }

        // A guest has to wait until the host has said which props they have too.
        if (_isWaiting && _listings.Any(IsUsable))
        {
            _isWaiting = false;
            AddToTree();
            _isInTree = true;
            foreach (TechListing listing in _listings.Where(listing => listing.IsBought && !tree.IsUnlocked(listing.Package.m_id)))
            {
                // Not List<UID>.Add, which stores a broken ID: interop passes the address of the boxed struct.
                tree.MarkPackageAsPurchased(listing.Package.m_id);
            }
        }

        if (!_isInTree)
        {
            return;
        }

        foreach (TechListing listing in _listings)
        {
            if (!listing.IsBought && tree.IsUnlocked(listing.Package.m_id))
            {
                listing.IsBought = true;
                _data?.Packages.Add(listing.Key);
            }
        }
    }

    /// <summary>
    /// Takes our bought packages out of the game for the save in progress.
    /// </summary>
    /// <param name="holdOut">Takes the changes out of this save and puts them back afterwards.</param>
    public void HoldOut(SaveHoldOut holdOut)
    {
        // A package bought this very frame must not slip into the save.
        Refresh();
        TechTreeSO.Instance tree = _isInTree ? Tree : null;
        if (tree == null || _listings.All(listing => !listing.IsBought))
        {
            return;
        }

        Il2CppSystem.Collections.Generic.List<UID> purchased = tree.m_purchasedPackages;
        Il2CppSystem.Collections.Generic.List<UID> applied = tree.m_appliedPackages;
        holdOut.TryTakeOutTogether(
            "the tech packages of mods",
            () =>
            {
                holdOut.TakeOut(
                    () => tree.m_purchasedPackages = WithoutOurs(purchased),
                    () => tree.m_purchasedPackages = purchased
                );
                holdOut.TakeOut(
                    () => tree.m_appliedPackages = WithoutOurs(applied),
                    () => tree.m_appliedPackages = applied
                );
            }
        );
    }

    /// <summary>
    /// Puts the packages into the tech tree, or throws when the tree has no tiers.
    /// </summary>
    private void AddToTree()
    {
        Il2CppSystem.Collections.Generic.List<TechTreeSO.Tier> tiers = Tree?.Source?.Tiers;
        if (tiers == null || tiers.Count == 0)
        {
            throw new InvalidOperationException("The game's tech tree has no tiers.");
        }

        TakeOutOfTree(tiers);
        List<List<int>> prices = PricesIn(tiers);
        Sprite icon = FindIcon(tiers);
        foreach (TechListing listing in _listings.Where(IsUsable))
        {
            TechTreeSO.Package package = listing.Package;
            int tier = TechPrices.IndexOf(
                listing.Tier,
                tiers.Count
            );
            package.EGOCost = package.EGOCost > 0 ? package.EGOCost : TechPrices.UsualIn(
                prices,
                tier
            );
            package.Icon = package.Icon == null ? icon : package.Icon;
            package.Contents = new Il2CppSystem.Collections.Generic.List<PackageContents>();
            foreach (PackageContents contents in listing.Unlocks.Where(unlock => unlock.Key.Registration.CanBePlaced).Select(unlock => unlock.Value))
            {
                package.Contents.Add(contents);
            }

            tiers[tier].Packages.Add(package);
            Plugin.Logger.LogInfo($"{listing.Key} is in tier {tier + 1} of {tiers.Count} of the tech tree for {package.EGOCost} EGO.");
        }
    }

    /// <summary>
    /// Takes our packages out of the tech tree, which can still have them from the last town.
    /// </summary>
    /// <param name="tiers">The tiers of the tech tree.</param>
    private void TakeOutOfTree(Il2CppSystem.Collections.Generic.List<TechTreeSO.Tier> tiers)
    {
        for (int i = 0; i < tiers.Count; i++)
        {
            Il2CppSystem.Collections.Generic.List<TechTreeSO.Package> packages = tiers[i].Packages;
            for (int j = packages.Count - 1; j >= 0; j--)
            {
                if (IsOurs(packages[j].m_id))
                {
                    packages.RemoveAt(j);
                }
            }
        }
    }

    /// <summary>
    /// True for the ID of one of our packages.
    /// </summary>
    /// <param name="id">The ID of any package.</param>
    private bool IsOurs(UID id)
    {
        string text = id?.ToString();
        return text != null && _listings.Any(listing => listing.IdText == text);
    }

    /// <summary>
    /// Returns a copy of a list without our packages.
    /// </summary>
    /// <param name="ids">IDs of packages; may be null.</param>
    private Il2CppSystem.Collections.Generic.List<UID> WithoutOurs(Il2CppSystem.Collections.Generic.List<UID> ids)
    {
        if (ids == null)
        {
            return null;
        }

        var copy = new Il2CppSystem.Collections.Generic.List<UID>(ids.Cast<Il2CppSystem.Collections.Generic.IEnumerable<UID>>());
        for (int i = copy.Count - 1; i >= 0; i--)
        {
            if (IsOurs(copy[i]))
            {
                copy.RemoveAt(i);
            }
        }

        return copy;
    }
}
