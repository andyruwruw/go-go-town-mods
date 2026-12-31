using System;
using System.Collections.Generic;
using Core.Actors.Types;
using Core.Visuals;
using Core.Visuals.Types;
using GoGoTownMods.Shared;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// The model of one item that has no actor. An item without a model shows as a parcel.
/// </summary>
public sealed class ItemModel
{
    /// <summary>
    /// The item types without a model that the log already names.
    /// </summary>
    private static readonly HashSet<string> Reported = new();

    /// <summary>
    /// The object that holds the model.
    /// </summary>
    private readonly GameObject _object;

    /// <summary>
    /// The game's models, which lends this one.
    /// </summary>
    private ActorVisuals _pool;

    /// <summary>
    /// The game's model, or null for a parcel.
    /// </summary>
    private ActorVisual _visual;

    /// <summary>
    /// Creates the model.
    /// </summary>
    /// <param name="type">The item type, or null for a parcel.</param>
    /// <param name="look">The meshes and materials to make a parcel from.</param>
    /// <param name="parent">The object to put it in.</param>
    /// <param name="height">Height above the parent.</param>
    public ItemModel(
        ItemActorType type,
        BeltLook look,
        Transform parent,
        float height
    )
    {
        _object = new GameObject("Model");
        _object.transform.SetParent(
            parent,
            false
        );
        _object.transform.localPosition = Vector3.up * height;
        if (type == null || !TryBorrow(type))
        {
            look.AddParcel(_object.transform);
        }
    }

    /// <summary>
    /// The object that holds the model.
    /// </summary>
    public Transform Holder => _object == null ? null : _object.transform;

    /// <summary>
    /// Removes the model and gives it back to the game's pool.
    /// </summary>
    public void Remove()
    {
        if (_object == null)
        {
            return;
        }

        try
        {
            GiveBack();
        }
        catch (Exception ex)
        {
            ModPlugin.Logger.LogWarning($"Returning an item model failed: {ex.Message}");
        }

        UnityEngine.Object.Destroy(_object);
    }

    /// <summary>
    /// Gets the item's model from the game, or returns false when there is none.
    /// <c>FakeActorVisual.Load</c> would do this for props, but it does nothing for items.
    /// </summary>
    /// <param name="type">The item type.</param>
    private bool TryBorrow(ItemActorType type)
    {
        string problem = "the game has none";
        try
        {
            _pool = _object.AddComponent<FakeActorVisual>().ActorVisuals;
            if (_pool != null && FakeActorVisual.TryGetAssetReference(
                type,
                0,
                out AssetReference model
            ))
            {
                _visual = _pool.GetActorVisual(
                    type,
                    model
                );
                Transform place = _visual.transform;
                place.SetParent(
                    _object.transform,
                    false
                );
                place.localPosition = Vector3.zero;
                place.localRotation = Quaternion.identity;
                _visual.gameObject.SetActive(true);
                return true;
            }
        }
        catch (Exception ex)
        {
            problem = ex.Message;
        }

        if (Reported.Add(type.name))
        {
            ModPlugin.Logger.LogWarning($"No model for {type.name} on belts, so it shows as a parcel: {problem}");
        }

        return false;
    }

    /// <summary>
    /// Gives a borrowed model back. The game hides it but leaves it where it is, so it has to leave our object first.
    /// Otherwise it would be destroyed with it while the game still has it in its pool.
    /// </summary>
    private void GiveBack()
    {
        if (_visual == null || _pool == null)
        {
            return;
        }

        _visual.transform.SetParent(
            _pool.transform,
            false
        );
        _pool.Return(_visual);
        _visual = null;
    }
}
