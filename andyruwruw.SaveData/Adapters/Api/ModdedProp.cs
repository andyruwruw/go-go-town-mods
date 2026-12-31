using System;
using Core.Actors.Types;
using Core.GameData.Data;
using GoGoTownMods.SaveData.Props;

namespace GoGoTownMods.SaveData;

/// <summary>
/// A prop your mod added to the game, returned by <see cref="SaveDataApi.RegisterProp"/>.
/// </summary>
public sealed class ModdedProp
{
    /// <summary>
    /// Raised when a placed actor got another ID while its town was loaded, with the old and the new ID.
    ///
    /// Actors keep their ID, except when the game gave it away while SaveData was not installed. Data you store by
    /// actor ID has to move along.
    /// </summary>
    public event Action<int, int> ActorIdChanged;

    /// <summary>
    /// Describes a prop that the game doesn't have yet.
    /// </summary>
    /// <param name="modId">The mod's GUID.</param>
    /// <param name="id">The prop's ID, unique within the mod.</param>
    /// <param name="create">Makes the type.</param>
    internal ModdedProp(
        string modId,
        string id,
        Func<PropActorType> create
    )
    {
        ModId = modId;
        Id = id;
        Create = create;
    }

    /// <summary>
    /// The GUID of the mod it belongs to.
    /// </summary>
    public string ModId { get; }

    /// <summary>
    /// The ID you gave it, unique within your mod.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// The game's own class for a prop, in the same lists as its own. Use it wherever the game takes one. The
    /// <c>ActorType</c> of every placed <c>Actor</c> of this prop is this one.
    /// </summary>
    /// <value>Null until the game has loaded its assets, and when the type could not be added.</value>
    public PropActorType Type { get; internal set; }

    /// <summary>
    /// Whether it works in the running town. False for a guest whose host doesn't have it.
    /// </summary>
    public bool CanBePlaced => Type != null && Number >= 0;

    /// <summary>
    /// Whether the build menu of the running town offers it.
    ///
    /// The game's save has a list of these. SaveData keeps your prop out of it, so set this in every town, also as a
    /// guest. True lets players place it as often as they like. For a limit, use <see cref="UnlockUpTo"/>.
    /// </summary>
    public bool IsUnlocked
    {
        get
        {
            GameData_Inventory_Props inventory = Type == null ? null : PropInventory.Find();
            return inventory != null && PropInventory.Has(
                inventory,
                Type
            );
        }

        set
        {
            if (value)
            {
                PropInventory.Add(
                    FindInventory(),
                    Type,
                    PropInventory.Unlimited
                );
            }
            else
            {
                PropInventory.Remove(
                    FindInventory(),
                    Type
                );
            }
        }
    }

    /// <summary>
    /// Offers it in the build menu of the running town, with a limit on how many can stand there at once.
    ///
    /// The game counts them, shows how many are left, and gives one back when one is deleted. If more than that stand
    /// already, they stay. Like <see cref="IsUnlocked"/>, set it in every town, and again to change the limit.
    /// </summary>
    /// <param name="quantity">The number of them, 0 or more.</param>
    public void UnlockUpTo(int quantity)
    {
        if (quantity < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                quantity,
                $"{Key}: for no limit, set IsUnlocked to true."
            );
        }

        PropInventory.Add(
            FindInventory(),
            Type,
            quantity
        );
    }

    /// <summary>
    /// The mod and the ID in one text, the same on every computer.
    /// </summary>
    internal string Key => $"{ModId}/{Id}";

    /// <summary>
    /// Makes the type, called once.
    /// </summary>
    internal Func<PropActorType> Create { get; }

    /// <summary>
    /// The number that stands for it in messages between host and guests, or -1 while it can't be used.
    /// </summary>
    internal int Number { get; set; } = -1;

    /// <summary>
    /// Raises <see cref="ActorIdChanged"/>.
    /// </summary>
    /// <param name="before">The ID it was stored with.</param>
    /// <param name="after">The ID it has now.</param>
    internal void OnActorIdChanged(
        int before,
        int after
    )
    {
        ActorIdChanged?.Invoke(
            before,
            after
        );
    }

    /// <summary>
    /// Returns the running town's list of what players can choose, or throws when there is none or no type yet.
    /// </summary>
    private GameData_Inventory_Props FindInventory()
    {
        return (Type == null ? null : PropInventory.Find())
            ?? throw new InvalidOperationException($"{Key}: wait until a town is loaded.");
    }
}
