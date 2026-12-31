using System;
using System.Runtime.InteropServices;
using GoGoTownMods.ConveyorBelts.Core;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Numerics = System.Numerics;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// A mesh of flaps that move. Gates only have one while something touches their flaps.
/// </summary>
public sealed class FlapMesh
{
    /// <summary>
    /// The places of the corners.
    /// </summary>
    private readonly Il2CppStructArray<Vector3> _places = new(FlapCurtain.Corners);

    /// <summary>
    /// The directions the corners face.
    /// </summary>
    private readonly Il2CppStructArray<Vector3> _normals = new(FlapCurtain.Corners);

    /// <summary>
    /// Creates it.
    /// </summary>
    /// <param name="mesh">A mesh of flaps for this object alone.</param>
    public FlapMesh(Mesh mesh)
    {
        Mesh = mesh;
        mesh.MarkDynamic();

        // As far as flaps can swing, so the game never hides them too early.
        mesh.bounds = new Bounds(
            new Vector3(
                0f,
                BeltSizes.GateBottom / 2f,
                0f
            ),
            new Vector3(
                1f,
                1.2f,
                1.2f
            )
        );
    }

    /// <summary>
    /// Returns the game's memory in the type that the core uses.
    /// </summary>
    /// <param name="values">Places or directions.</param>
    private static Span<Numerics.Vector3> ToCore(Il2CppStructArray<Vector3> values)
    {
        return MemoryMarshal.Cast<Vector3, Numerics.Vector3>(values.AsSpan());
    }

    /// <summary>
    /// The mesh.
    /// </summary>
    public Mesh Mesh { get; }

    /// <summary>
    /// Shows how a curtain hangs now.
    /// </summary>
    /// <param name="curtain">The curtain.</param>
    public void Show(FlapCurtain curtain)
    {
        curtain.Write(
            ToCore(_places),
            ToCore(_normals)
        );
        Mesh.vertices = _places;
        Mesh.normals = _normals;
    }
}
