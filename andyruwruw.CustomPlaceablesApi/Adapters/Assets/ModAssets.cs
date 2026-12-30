using System;
using System.Collections.Generic;
using GoGoTownMods.CustomPlaceables.BuildMenu;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GoGoTownMods.CustomPlaceables.Assets;

/// <summary>
/// Pictures and models made by mods, behind the asset references the game expects.
///
/// The game only passes references around and loads them when it shows something. The patches in AssetPatches answer
/// for the references made here, so the game never looks for them in its own files.
/// </summary>
internal sealed class ModAssets
{
    /// <summary>
    /// The pictures, by the key of their reference.
    /// </summary>
    private readonly Dictionary<string, Sprite> _sprites = new(StringComparer.Ordinal);

    /// <summary>
    /// Makes a copy of each model, by the key of its reference.
    /// </summary>
    private readonly Dictionary<string, Func<GameObject>> _models = new(StringComparer.Ordinal);

    /// <summary>
    /// The prop or package whose pictures and models are being made now.
    /// </summary>
    private string _owner;

    /// <summary>
    /// The number of pictures made for <see cref="_owner"/>.
    /// </summary>
    private int _spriteCount;

    /// <summary>
    /// The number of models made for <see cref="_owner"/>.
    /// </summary>
    private int _modelCount;

    /// <summary>
    /// Keeps a picture when a town is loaded, which unloads everything that only a mod still refers to.
    /// </summary>
    /// <param name="sprite">The picture.</param>
    public static void Keep(Sprite sprite)
    {
        sprite.hideFlags |= HideFlags.DontUnloadUnusedAsset;
        sprite.texture.hideFlags |= HideFlags.DontUnloadUnusedAsset;
    }

    /// <summary>
    /// Names what is made from now on after a prop or package, so it has the same key on every computer.
    /// </summary>
    /// <param name="owner">"prop" or "package", a slash, and its key, because one of each can have the same.</param>
    public void StartFor(string owner)
    {
        _owner = owner;
        _spriteCount = 0;
        _modelCount = 0;
    }

    /// <summary>
    /// Makes a reference to a picture, or returns null for none.
    /// </summary>
    /// <param name="sprite">The picture, or null.</param>
    public AssetReferenceSprite AddSprite(Sprite sprite)
    {
        if (sprite == null)
        {
            return null;
        }

        string key = MenuTexts.Id($"sprite/{_owner}/{_spriteCount++}").ToString();
        Keep(sprite);
        _sprites[key] = sprite;
        return new AssetReferenceSprite(key);
    }

    /// <summary>
    /// Makes a reference to a model.
    /// </summary>
    /// <param name="create">Makes one copy of the model.</param>
    public AssetReferenceGameObject AddModel(Func<GameObject> create)
    {
        string key = MenuTexts.Id($"model/{_owner}/{_modelCount++}").ToString();
        _models[key] = create;
        return new AssetReferenceGameObject(key);
    }

    /// <summary>
    /// Whether a reference is to a model of a mod.
    /// </summary>
    /// <param name="reference">Any reference of the game, or null.</param>
    public bool HasModel(AssetReference reference)
    {
        string key = reference?.AssetGUID;
        return key != null && _models.ContainsKey(key);
    }

    /// <summary>
    /// Gives the picture behind a reference, or returns false when it is one of the game's own.
    /// </summary>
    /// <param name="reference">Any reference of the game, or null.</param>
    /// <param name="sprite">The picture.</param>
    public bool TryGetSprite(
        AssetReference reference,
        out Sprite sprite
    )
    {
        sprite = null;
        string key = reference?.AssetGUID;
        return key != null && _sprites.TryGetValue(
            key,
            out sprite
        );
    }

    /// <summary>
    /// Makes one copy of the model behind a reference. An empty one stands in when the mod's function fails.
    /// </summary>
    /// <param name="reference">A reference made by <see cref="AddModel"/>.</param>
    public GameObject CreateModel(AssetReference reference)
    {
        GameObject model = null;
        try
        {
            model = _models[reference.AssetGUID]();
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogError($"A mod's function for a model failed. {ex}");
        }

        return model == null ? new GameObject("Missing model of a mod") : model;
    }
}
