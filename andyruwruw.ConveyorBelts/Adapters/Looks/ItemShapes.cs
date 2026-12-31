using System.Collections.Generic;
using System.Runtime.InteropServices;
using GoGoTownMods.ConveyorBelts.Core;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Numerics = System.Numerics;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// The shapes of items, read from their models once per item type.
/// </summary>
public sealed class ItemShapes
{
    /// <summary>
    /// The shape of an item without a model that can be read or measured.
    /// </summary>
    private static readonly ItemShape Parcel = ItemShape.Box(
        new Numerics.Vector3(
            -0.15f,
            0f,
            -0.15f
        ),
        new Numerics.Vector3(
            0.15f,
            BeltLook.ParcelHeight,
            0.15f
        )
    );

    /// <summary>
    /// The shapes by the name of the item type.
    /// </summary>
    private readonly Dictionary<string, ItemShape> _shapes = new();

    /// <summary>
    /// Reads the shape of a model. The game doesn't let mods read all of its meshes, but most items have a simpler one
    /// for the distance that can be read. Without any, the model counts as a box.
    /// </summary>
    /// <param name="model">The object with the model.</param>
    private static ItemShape Read(Transform model)
    {
        var corners = new List<Numerics.Vector3>();
        var triangles = new List<int>();
        var low = new Numerics.Vector3(float.MaxValue);
        var high = new Numerics.Vector3(float.MinValue);
        foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
        {
            Mesh mesh = filter.sharedMesh;
            if (mesh == null)
            {
                continue;
            }

            Numerics.Matrix4x4 place = ToCore(model.worldToLocalMatrix * filter.transform.localToWorldMatrix);
            foreach (Numerics.Vector3 corner in CornersOf(mesh.bounds))
            {
                var moved = Numerics.Vector3.Transform(
                    corner,
                    place
                );
                low = Numerics.Vector3.Min(
                    low,
                    moved
                );
                high = Numerics.Vector3.Max(
                    high,
                    moved
                );
            }

            if (!mesh.isReadable)
            {
                continue;
            }

            int first = corners.Count;
            Il2CppStructArray<Vector3> places = mesh.vertices;
            foreach (Numerics.Vector3 corner in MemoryMarshal.Cast<Vector3, Numerics.Vector3>(places.AsSpan()))
            {
                corners.Add(Numerics.Vector3.Transform(
                    corner,
                    place
                ));
            }

            foreach (int corner in mesh.triangles.AsSpan())
            {
                triangles.Add(first + corner);
            }
        }

        if (corners.Count > 0)
        {
            return new ItemShape(
                corners,
                triangles
            );
        }

        return low.X > high.X ? Parcel : ItemShape.Box(
            low,
            high
        );
    }

    /// <summary>
    /// Returns the corners of a box.
    /// </summary>
    /// <param name="box">The box.</param>
    private static IEnumerable<Numerics.Vector3> CornersOf(Bounds box)
    {
        Vector3 min = box.min;
        Vector3 max = box.max;
        for (int corner = 0; corner < 8; corner++)
        {
            yield return new Numerics.Vector3(
                (corner & 1) == 0 ? min.x : max.x,
                (corner & 2) == 0 ? min.y : max.y,
                (corner & 4) == 0 ? min.z : max.z
            );
        }
    }

    /// <summary>
    /// Copies a matrix into the type that the core uses, which has rows and columns the other way around.
    /// </summary>
    /// <param name="matrix">The matrix.</param>
    private static Numerics.Matrix4x4 ToCore(Matrix4x4 matrix)
    {
        return new Numerics.Matrix4x4(
            matrix.m00,
            matrix.m10,
            matrix.m20,
            0f,
            matrix.m01,
            matrix.m11,
            matrix.m21,
            0f,
            matrix.m02,
            matrix.m12,
            matrix.m22,
            0f,
            matrix.m03,
            matrix.m13,
            matrix.m23,
            1f
        );
    }

    /// <summary>
    /// Returns the shape of an item.
    /// </summary>
    /// <param name="name">The name of its type, or null for a parcel.</param>
    /// <param name="model">The object with its model.</param>
    public ItemShape Of(
        string name,
        Transform model
    )
    {
        if (name == null || model == null)
        {
            return Parcel;
        }

        if (!_shapes.TryGetValue(
            name,
            out ItemShape shape
        ))
        {
            shape = Read(model);
            _shapes.Add(
                name,
                shape
            );
        }

        return shape;
    }
}
