using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Draws the items on the pieces, and the items that are set for them. The game draws the pieces themselves.
/// </summary>
public sealed class BeltRenderer
{
    /// <summary>
    /// Size of the models that show which item is set, as a factor of the item's own size.
    /// </summary>
    private const float FilterScale = 0.45f;

    /// <summary>
    /// Height of the models that show a sorter's items, in cells.
    /// </summary>
    private const float SorterHeight = 0.42f;

    /// <summary>
    /// How far the models that show a sorter's items are from the middle of the piece, in cells.
    /// </summary>
    private const float FilterDistance = 0.4f;

    /// <summary>
    /// How high an item hops on its way out of a building or a player's hands, in cells.
    /// </summary>
    private const float HopHeight = 0.25f;

    /// <summary>
    /// Time an item takes from a player's hands to the belt, in seconds.
    /// </summary>
    private const float HopSeconds = 0.25f;

    /// <summary>
    /// The sides an item can be set for.
    /// </summary>
    private static readonly Side[] FilterSides = { Side.Left, Side.Front, Side.Right };

    /// <summary>
    /// The pieces with their items.
    /// </summary>
    private readonly BeltNetwork _network;

    /// <summary>
    /// The game's item types.
    /// </summary>
    private readonly ItemCatalog _items;

    /// <summary>
    /// The meshes and materials to make parcels from.
    /// </summary>
    private readonly BeltLook _look;

    /// <summary>
    /// The places and shapes of the pieces.
    /// </summary>
    private readonly PieceModels _models;

    /// <summary>
    /// The buildings next to the belts.
    /// </summary>
    private readonly MachineAccess _machines;

    /// <summary>
    /// Models of the items on the belts.
    /// </summary>
    private readonly Dictionary<BeltItem, ItemVisual> _itemVisuals = new();

    /// <summary>
    /// The items that are on their way from a player's hands to a belt, or fall onto it from the top of others: where
    /// they were, in Unity's world, when they left, and how high they hop.
    /// </summary>
    private readonly Dictionary<BeltItem, (Vector3 From, float Start, float Height)> _hops = new();

    /// <summary>
    /// The items that lay on top of others when they were last shown.
    /// </summary>
    private readonly HashSet<BeltItem> _onTop = new();

    /// <summary>
    /// Models that show which items are set.
    /// </summary>
    private readonly List<ItemVisual> _filterVisuals = new();

    /// <summary>
    /// The object that holds everything this class draws.
    /// </summary>
    private GameObject _root;

    /// <summary>
    /// The <see cref="PieceModels.Revision"/> that <see cref="_filterVisuals"/> are from.
    /// </summary>
    private int _shownRevision = -1;

    /// <summary>
    /// Creates the renderer. <see cref="Tick"/> draws the items.
    /// </summary>
    /// <param name="network">The pieces with their items.</param>
    /// <param name="items">The game's item types.</param>
    /// <param name="look">The meshes and materials to make parcels from.</param>
    /// <param name="models">Where the pieces are, and their shapes.</param>
    /// <param name="machines">The buildings next to the belts.</param>
    public BeltRenderer(
        BeltNetwork network,
        ItemCatalog items,
        BeltLook look,
        PieceModels models,
        MachineAccess machines
    )
    {
        _network = network;
        _items = items;
        _look = look;
        _models = models;
        _machines = machines;
    }

    /// <summary>
    /// Returns a step up.
    /// </summary>
    /// <param name="step">A step from one cell to the next.</param>
    /// <param name="height">The height in cells.</param>
    private static Vector3 Up(
        Vector3 step,
        float height
    )
    {
        return Vector3.up * (height * step.magnitude);
    }

    /// <summary>
    /// Removes item models from the game.
    /// </summary>
    /// <param name="visuals">The models to remove.</param>
    private static void RemoveAll(IEnumerable<ItemVisual> visuals)
    {
        foreach (ItemVisual visual in visuals)
        {
            visual.Remove();
        }
    }

    /// <summary>
    /// Returns the place of an item between two cells, and how it is turned.
    /// </summary>
    /// <param name="from">The middle of the first cell, on the floor.</param>
    /// <param name="to">The middle of the second cell, on the floor.</param>
    /// <param name="way">Where it is on its way, see <see cref="ItemPath.At"/>.</param>
    private static (Vector3 Place, Quaternion Turn) OnWay(
        Vector3 from,
        Vector3 to,
        (float Along, float Height, float Degrees) way
    )
    {
        Vector3 step = to - from;
        step.y = 0f;
        return (Vector3.LerpUnclamped(
            from,
            to,
            way.Along
        ) + Up(
            step,
            way.Height
        ), way.Degrees == 0f ? Quaternion.identity : Quaternion.AngleAxis(
            way.Degrees,
            Vector3.Cross(
                Vector3.up,
                step
            )
        ));
    }

    /// <summary>
    /// Shows an item hop to the belt it was just put on.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="from">Where it was, in Unity's world.</param>
    public void Hop(
        BeltItem item,
        Vector3 from
    )
    {
        _hops[item] = (from, Time.time, HopHeight);
    }

    /// <summary>
    /// Follows changes of the pieces, and moves the items.
    /// </summary>
    public void Tick()
    {
        EnsureRoot();
        if (_shownRevision != _models.Revision)
        {
            ShowFilters();
        }

        MoveItems();
    }

    /// <summary>
    /// Returns the models of the items on a piece, and of those on their way to it and out of it.
    /// </summary>
    /// <param name="belt">The piece, or null for none.</param>
    public IEnumerable<ItemVisual> On(Belt belt)
    {
        if (belt == null)
        {
            yield break;
        }

        foreach (BeltItem item in new[] { belt.Item, belt.Joining, belt.Leaving, belt.OnTop })
        {
            ItemVisual visual = VisualOf(item);
            if (visual != null)
            {
                yield return visual;
            }
        }
    }

    /// <summary>
    /// Returns the model of an item, or null while it has none.
    /// </summary>
    /// <param name="item">The item, or null.</param>
    public ItemVisual VisualOf(BeltItem item)
    {
        return item != null && _itemVisuals.TryGetValue(
            item,
            out ItemVisual visual
        ) ? visual : null;
    }

    /// <summary>
    /// Removes everything this class has drawn. The next <see cref="Tick"/> draws it again.
    /// </summary>
    public void Clear()
    {
        _hops.Clear();
        _onTop.Clear();
        if (_root == null && _itemVisuals.Count == 0)
        {
            return;
        }

        RemoveAll(_itemVisuals.Values);
        _itemVisuals.Clear();
        RemoveAll(_filterVisuals);
        _filterVisuals.Clear();
        if (_root != null)
        {
            UnityEngine.Object.Destroy(_root);
        }

        _root = null;
        _shownRevision = -1;
    }

    /// <summary>
    /// Creates the object that holds everything, unless it still exists.
    /// </summary>
    private void EnsureRoot()
    {
        if (_root != null)
        {
            return;
        }

        Clear();
        _root = new GameObject("ConveyorBelts");
        UnityEngine.Object.DontDestroyOnLoad(_root);
    }

    /// <summary>
    /// Shows the items that are set for the pieces as small models: a smart grabber's on its gate, a sorter's on the
    /// side they leave to.
    /// </summary>
    private void ShowFilters()
    {
        RemoveAll(_filterVisuals);
        _filterVisuals.Clear();
        foreach (Belt belt in _network.Belts.Where(belt => belt.Setup.Items.Count > 0))
        {
            if (!_models.TryGetCentre(
                belt.Cell,
                out Vector3 centre
            ))
            {
                continue;
            }

            foreach (Side side in FilterSides.Where(side => belt.Filter(side) != null))
            {
                int turns = belt.Kind == BeltKind.Sorter ? (int)side : 2;
                SideShape shape = _models.ShapeOf(belt)[turns];
                bool hasGate = PieceShaper.HasGate(
                    belt.Kind,
                    turns,
                    shape
                );
                Vector3 step = TownGrid.StepVector(belt.Facing.Turn(turns));
                var filter = new ItemVisual(
                    _items.Find(belt.Filter(side)),
                    _look,
                    _root.transform,
                    FilterScale
                );
                filter.MoveTo(
                    centre
                        + (step * (hasGate ? BeltSizes.FlapsAt(shape) : FilterDistance))
                        + Up(
                            step,
                            hasGate ? BeltSizes.GateTop : SorterHeight
                        ),
                    Quaternion.identity
                );
                _filterVisuals.Add(filter);
            }
        }

        _shownRevision = _models.Revision;
    }

    /// <summary>
    /// Moves the models of all items, and removes those of items that are gone.
    /// </summary>
    private void MoveItems()
    {
        HashSet<BeltItem> shown = new();
        foreach (Belt belt in _network.Belts)
        {
            if (!_models.TryGetCentre(
                belt.Cell,
                out Vector3 centre
            ))
            {
                continue;
            }

            float pile = 0f;
            if (belt.Item != null && PlaceOf(
                belt,
                centre
            ) is (Vector3 Place, Quaternion Turn) place)
            {
                if (_onTop.Remove(belt.Item) && _itemVisuals.TryGetValue(
                    belt.Item,
                    out ItemVisual above
                ))
                {
                    _hops[belt.Item] = (above.Place, Time.time, 0f);
                }

                pile = Show(
                    belt.Item,
                    belt.Item.Count - (belt.Joining?.Count ?? 0),
                    place,
                    shown
                ).Height;
            }

            if (belt.Joining != null)
            {
                Show(
                    belt.Joining,
                    belt.Joining.Count,
                    ComingTo(
                        belt,
                        centre,
                        belt.Joining,
                        belt.Joining.Travel,
                        pile
                    ),
                    shown
                );
            }

            if (belt.OnTop != null)
            {
                _onTop.Add(belt.OnTop);
                Show(
                    belt.OnTop,
                    belt.OnTop.Count,
                    (centre + (Vector3.up * pile) + Up(
                        TownGrid.StepVector(belt.Facing),
                        ItemPath.RestAt(belt.Kind)
                    ), Quaternion.identity),
                    shown
                );
            }

            if (belt.Leaving?.IsInBuilding == false)
            {
                Show(
                    belt.Leaving,
                    belt.Leaving.Count,
                    OnWay(
                        centre,
                        NeighbourOf(
                            belt.Cell,
                            centre,
                            belt.Leaving.Heading
                        ),
                        ItemPath.At(
                            belt.Kind,
                            null,
                            belt.Leaving.Travel,
                            0f,
                            HeightBelow(belt.Leaving) / TownGrid.StepVector(belt.Leaving.Heading).magnitude
                        )
                    ),
                    shown
                );
            }
        }

        foreach (BeltItem gone in _itemVisuals.Keys.Where(item => !shown.Contains(item)).ToList())
        {
            _itemVisuals[gone].Remove();
            _itemVisuals.Remove(gone);
            _hops.Remove(gone);
            _onTop.Remove(gone);
        }
    }

    /// <summary>
    /// Returns the place of a piece's item. One that was just taken out of a building hops from its old place to the
    /// wall first. Null while it does and that place is not known.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="centre">The position of the piece.</param>
    private (Vector3 Place, Quaternion Turn)? PlaceOf(
        Belt belt,
        Vector3 centre
    )
    {
        Direction back = belt.Item.Heading.Opposite();
        SideShape side = _models.ShapeOf(belt)[back.TurnsFrom(belt.Facing)];
        float outside = 1f - BeltSizes.HandOverAt(side.Reach);
        if (side.End != SideEnd.Building || belt.Item.Travel >= outside)
        {
            return ComingTo(
                belt,
                centre,
                belt.Item,
                belt.Item.Travel
            );
        }

        float way = belt.Item.Travel / outside;
        return _machines.PlaceTaken(belt.Cell) is Vector3 start
            ? (Vector3.Lerp(
                start,
                ComingTo(
                    belt,
                    centre,
                    belt.Item,
                    outside
                ).Place,
                way
            ) + Up(
                TownGrid.StepVector(back),
                HopHeight * 4f * way * (1f - way)
            ), Quaternion.identity)
            : null;
    }

    /// <summary>
    /// Returns the place of an item on its way to a piece, and how it is turned.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="centre">The position of the piece.</param>
    /// <param name="item">The item.</param>
    /// <param name="travel">How far it has come, from 0 to 1.</param>
    /// <param name="pile">How high the stack is that it lands on, in Unity's world.</param>
    private (Vector3 Place, Quaternion Turn) ComingTo(
        Belt belt,
        Vector3 centre,
        BeltItem item,
        float travel,
        float pile = 0f
    )
    {
        Direction back = item.Heading.Opposite();
        float cell = TownGrid.StepVector(item.Heading).magnitude;
        return OnWay(
            NeighbourOf(
                belt.Cell,
                centre,
                back
            ),
            centre,
            ItemPath.At(
                _network.At(belt.Cell.Step(back))?.Kind,
                belt.Kind,
                travel,
                pile / cell,
                HeightBelow(item) / cell
            )
        );
    }

    /// <summary>
    /// Returns how high the stack is that an item was taken off, in Unity's world.
    /// </summary>
    /// <param name="item">The item.</param>
    private float HeightBelow(BeltItem item)
    {
        return item.Below == 0 ? 0f : ItemVisual.HeightBelow(
            _items.Find(item.Name),
            item.Count,
            item.Below
        );
    }

    /// <summary>
    /// Shows an item and returns its model.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="count">How many items to show in the stack.</param>
    /// <param name="place">The place of its lowest point, and how it is turned.</param>
    /// <param name="shown">The items shown in this frame. This one is added.</param>
    private ItemVisual Show(
        BeltItem item,
        int count,
        (Vector3 Place, Quaternion Turn) place,
        HashSet<BeltItem> shown
    )
    {
        shown.Add(item);
        if (!_itemVisuals.TryGetValue(
            item,
            out ItemVisual visual
        ))
        {
            visual = new ItemVisual(
                _items.Find(item.Name),
                _look,
                _root.transform,
                1f
            );
            _itemVisuals.Add(
                item,
                visual
            );
        }

        visual.SetCount(count);
        visual.MoveTo(
            HopTo(
                item,
                place.Place
            ),
            place.Turn
        );
        return visual;
    }

    /// <summary>
    /// Returns the place of an item that may still be on its way from a player's hands or from the top of others.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="place">Its place on the belt.</param>
    private Vector3 HopTo(
        BeltItem item,
        Vector3 place
    )
    {
        if (!_hops.TryGetValue(
            item,
            out (Vector3 From, float Start, float Height) hop
        ))
        {
            return place;
        }

        float way = (Time.time - hop.Start) / HopSeconds;
        if (way >= 1f)
        {
            _hops.Remove(item);
            return place;
        }

        return Vector3.Lerp(
            hop.From,
            place,
            way
        ) + (Vector3.up * (hop.Height * 4f * way * (1f - way)));
    }

    /// <summary>
    /// Returns the position of the next cell, with the height of the piece there. Without a piece it counts as level
    /// with this cell.
    /// </summary>
    /// <param name="cell">The cell to start from.</param>
    /// <param name="centre">Its position.</param>
    /// <param name="direction">The direction of the next cell.</param>
    private Vector3 NeighbourOf(
        Cell cell,
        Vector3 centre,
        Direction direction
    )
    {
        return _models.TryGetCentre(
            cell.Step(direction),
            out Vector3 next
        ) ? next : centre + TownGrid.StepVector(direction);
    }
}
