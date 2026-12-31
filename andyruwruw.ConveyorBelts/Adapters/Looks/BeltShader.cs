using System;
using System.Linq;
using GoGoTownMods.Shared;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Finds the shaders the pieces are drawn with.
/// </summary>
public static class BeltShader
{
    /// <summary>
    /// The address of a material in the game's files that uses <see cref="Lit"/>.
    /// </summary>
    private const string LitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Lit.mat";

    /// <summary>
    /// The address of the material of the lamps in the game's subway map, which glows.
    /// </summary>
    private const string GlowMaterial = "Assets/Content/Materials/SubwayMapIllum.mat";

    /// <summary>
    /// The shader that reacts to light and shadows.
    /// </summary>
    private const string Lit = "Universal Render Pipeline/Lit";

    /// <summary>
    /// A shader that every game has, which ignores light.
    /// </summary>
    private const string Flat = "Sprites/Default";

    /// <summary>
    /// Returns the lit shader, or a flat one when the game doesn't have it.
    ///
    /// Shader.Find only knows the shaders in the game's own program, and this one is in its asset files. Loading the
    /// material also keeps the shader in memory, which finding a loaded one would not.
    /// </summary>
    public static Shader Find()
    {
        Shader shader = Load(LitMaterial)?.shader ?? FindLoaded();
        if (shader != null)
        {
            ModPlugin.Logger.LogInfo($"Belts are drawn with the {shader.name} shader.");
            return shader;
        }

        ModPlugin.Logger.LogWarning($"The game has no {Lit} shader, so belts are drawn without light.");
        return Shader.Find(Flat);
    }

    /// <summary>
    /// Returns a new material that glows in one colour, or null when the game doesn't have the one it is made from.
    /// </summary>
    /// <param name="color">The colour.</param>
    /// <param name="strength">How bright it glows, as a factor.</param>
    public static Material CreateGlow(
        Color color,
        float strength
    )
    {
        Material original = Load(GlowMaterial);
        if (original == null)
        {
            return null;
        }

        var material = new Material(original);
        material.SetTexture(
            "_AlbedoMap",
            Texture2D.whiteTexture
        );
        material.SetColor(
            "_AlbedoColor",
            color
        );
        material.SetFloat(
            "_EmissionMul",
            strength
        );
        return material;
    }

    /// <summary>
    /// Loads a material from the game's files, or returns null when that fails.
    /// </summary>
    /// <param name="address">Its address.</param>
    private static Material Load(string address)
    {
        try
        {
            Material material = Addressables.LoadAssetAsync<Material>((Il2CppSystem.String)address).WaitForCompletion();
            return material == null ? null : material;
        }
        catch (Exception ex)
        {
            ModPlugin.Logger.LogWarning($"{address} could not be loaded: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Finds the shader among those that something in the game uses now, or returns null.
    /// </summary>
    private static Shader FindLoaded()
    {
        return Resources.FindObjectsOfTypeAll(Il2CppType.Of<Shader>())
            .Select(asset => asset.TryCast<Shader>())
            .FirstOrDefault(shader => shader != null && shader.name == Lit);
    }
}
