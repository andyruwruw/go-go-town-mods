using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;
using Numerics = System.Numerics;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Makes the pictures of the pieces for the build menu.
/// </summary>
public static class PieceIcon
{
    /// <summary>
    /// Creates the picture of a piece.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="look">The number of its look.</param>
    public static Sprite Create(
        BeltKind kind,
        int look
    )
    {
        Color32 color = PieceColors.Of(
            kind,
            look
        );
        return ToSprite(
            PiecePicture.Paint(
                kind,
                look,
                new Numerics.Vector3(
                    color.r,
                    color.g,
                    color.b
                )
            ),
            PiecePicture.Size
        );
    }

    /// <summary>
    /// Creates the picture of the group the pieces are in.
    /// </summary>
    public static Sprite CreateMenu()
    {
        return ToSprite(
            MenuPicture.Paint(),
            MenuPicture.Size
        );
    }

    /// <summary>
    /// Makes a sprite that stays in memory.
    /// </summary>
    /// <param name="picture">Red, green, blue, and alpha of each pixel, row by row from the bottom left.</param>
    /// <param name="size">Width and height of the picture, in pixels.</param>
    private static Sprite ToSprite(
        byte[] picture,
        int size
    )
    {
        var pixels = new Color32[size * size];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = new Color32(
                picture[i * 4],
                picture[(i * 4) + 1],
                picture[(i * 4) + 2],
                picture[(i * 4) + 3]
            );
        }

        var texture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        )
        {
            hideFlags = HideFlags.DontUnloadUnusedAsset,
        };
        texture.SetPixels32(pixels);
        texture.Apply();
        Sprite sprite = Sprite.Create(
            texture,
            new Rect(
                0f,
                0f,
                size,
                size
            ),
            new Vector2(
                0.5f,
                0.5f
            )
        );
        sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return sprite;
    }
}
