using System;
using System.Collections.Generic;
using Core.Actors.Types;
using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;
using Numerics = System.Numerics;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// The pile of models that shows an item or a stack on a belt.
/// </summary>
public sealed class ItemVisual
{
    /// <summary>
    /// The most models in one pile.
    /// </summary>
    private const int MaxModels = 5;

    /// <summary>
    /// The item type, or null for parcels.
    /// </summary>
    private readonly ItemActorType _type;

    /// <summary>
    /// The meshes and materials to make parcels from.
    /// </summary>
    private readonly BeltLook _look;

    /// <summary>
    /// Height of one model in the pile.
    /// </summary>
    private readonly float _spacing;

    /// <summary>
    /// The object that holds the pile.
    /// </summary>
    private readonly GameObject _holder;

    /// <summary>
    /// The shape of one item, once something has asked for it.
    /// </summary>
    private ItemShape _shape;

    /// <summary>
    /// The models in the pile, lowest first.
    /// </summary>
    private readonly List<ItemModel> _models = new();

    /// <summary>
    /// Creates a pile with one item.
    /// </summary>
    /// <param name="type">The item type, or null for parcels.</param>
    /// <param name="look">The meshes and materials to make parcels from.</param>
    /// <param name="parent">The object to put it in.</param>
    /// <param name="scale">Size as a factor of the item's own size.</param>
    public ItemVisual(
        ItemActorType type,
        BeltLook look,
        Transform parent,
        float scale
    )
    {
        _type = type;
        _look = look;
        _spacing = SpacingOf(type);
        _holder = new GameObject("Item");
        _holder.transform.SetParent(
            parent,
            false
        );
        _holder.transform.localScale = Vector3.one * scale;
        SetCount(1);
    }

    /// <summary>
    /// Returns how high the models are that are left below some items when those are taken off a stack.
    /// </summary>
    /// <param name="type">The item type, or null for parcels.</param>
    /// <param name="count">Number of items that are taken off.</param>
    /// <param name="below">Number of items that stay.</param>
    public static float HeightBelow(
        ItemActorType type,
        int count,
        int below
    )
    {
        return (ModelsFor(count + below) - ModelsFor(count)) * SpacingOf(type);
    }

    /// <summary>
    /// Returns the height of one model in a pile.
    /// </summary>
    /// <param name="type">The item type, or null for parcels.</param>
    private static float SpacingOf(ItemActorType type)
    {
        return type == null ? BeltLook.ParcelHeight : ItemCatalog.HeightOf(type);
    }

    /// <summary>
    /// Returns how many models show a number of items.
    /// </summary>
    /// <param name="count">Number of items.</param>
    private static int ModelsFor(int count)
    {
        return Math.Clamp(
            count,
            1,
            MaxModels
        );
    }

    /// <summary>
    /// The position of its lowest point, in Unity's world.
    /// </summary>
    public Vector3 Place { get; private set; }

    /// <summary>
    /// Height of the pile.
    /// </summary>
    public float Height => _models.Count * _spacing;

    /// <summary>
    /// Describes the pile for the flaps of a gate.
    /// </summary>
    /// <param name="flaps">The place below the middle of the flaps, in Unity's world.</param>
    /// <param name="outwards">The direction the gate faces.</param>
    public FlapThing ToThing(
        Vector3 flaps,
        Direction outwards
    )
    {
        Vector3 offset = Place - flaps;
        return new FlapThing
        {
            Shape = Shape,
            Turns = (int)outwards,
            Place = new Numerics.Vector3(
                Vector3.Dot(
                    offset,
                    TownGrid.StepVector(outwards.Turn(1))
                ),
                offset.y,
                Vector3.Dot(
                    offset,
                    TownGrid.StepVector(outwards)
                )
            ),
            Pile = Height - _spacing,
        };
    }

    /// <summary>
    /// Describes the pile for the claw of a splitter.
    /// </summary>
    /// <param name="centre">The middle of the splitter at its underside, in Unity's world.</param>
    /// <param name="facing">The direction the splitter faces.</param>
    public ClawLoad ToLoad(
        Vector3 centre,
        Direction facing
    )
    {
        Vector3 offset = Place - centre;
        return new ClawLoad
        {
            Along = Vector3.Dot(
                offset,
                TownGrid.StepVector(facing)
            ),
            Top = offset.y + Height,
            Thickness = _spacing,
            Radius = Shape.GripRadius,
        };
    }

    /// <summary>
    /// Adds or removes models to match a number of items, up to <see cref="MaxModels"/>.
    /// </summary>
    /// <param name="count">Number of items.</param>
    public void SetCount(int count)
    {
        int wanted = ModelsFor(count);
        while (_models.Count > wanted)
        {
            _models[^1].Remove();
            _models.RemoveAt(_models.Count - 1);
        }

        while (_models.Count < wanted && _holder != null)
        {
            _models.Add(new ItemModel(
                _type,
                _look,
                _holder.transform,
                _models.Count * _spacing
            ));
        }
    }

    /// <summary>
    /// Moves the pile.
    /// </summary>
    /// <param name="position">The new position of its lowest point, in Unity's world.</param>
    /// <param name="turn">How it is turned.</param>
    public void MoveTo(
        Vector3 position,
        Quaternion turn
    )
    {
        Place = position;
        if (_holder != null)
        {
            _holder.transform.SetPositionAndRotation(
                position,
                turn
            );
        }
    }

    /// <summary>
    /// Removes the pile from the game.
    /// </summary>
    public void Remove()
    {
        foreach (ItemModel model in _models)
        {
            model.Remove();
        }

        _models.Clear();
        if (_holder != null)
        {
            UnityEngine.Object.Destroy(_holder);
        }
    }

    /// <summary>
    /// The shape of one item, which is read from its model the first time.
    /// </summary>
    private ItemShape Shape => _shape ??= _look.ItemShapes.Of(
        _type?.name,
        _models.Count > 0 ? _models[0].Holder : null
    );
}
