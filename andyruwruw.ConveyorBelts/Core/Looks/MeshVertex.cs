using System.Numerics;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// One corner of a model's surface.
/// </summary>
public readonly struct MeshVertex
{
    /// <summary>
    /// Creates a corner.
    /// </summary>
    /// <param name="position">Where it is, in cells.</param>
    /// <param name="normal">The direction the surface faces there, with a length of 1.</param>
    /// <param name="texture">Its place on the texture.</param>
    public MeshVertex(
        Vector3 position,
        Vector3 normal,
        Vector2 texture
    )
    {
        Position = position;
        Normal = normal;
        Texture = texture;
    }

    /// <summary>
    /// Its position, in cells.
    /// </summary>
    public Vector3 Position { get; }

    /// <summary>
    /// The direction the surface faces there, with a length of 1.
    /// </summary>
    public Vector3 Normal { get; }

    /// <summary>
    /// Its place on the texture.
    /// </summary>
    public Vector2 Texture { get; }
}
