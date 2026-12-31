using System.Numerics;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>Checks models.</summary>
public static class MeshCheck
{
    /// <summary>Checks that every triangle has an area and faces the way its corners do.</summary>
    public static void IsValid(MeshData mesh)
    {
        Assert.NotEmpty(mesh.Triangles);
        Assert.All(
            mesh.Vertices,
            vertex => Assert.Equal(
                1f,
                vertex.Normal.Length(),
                3
            )
        );
        for (int i = 0; i < mesh.Triangles.Count; i += 3)
        {
            MeshVertex a = mesh.Vertices[mesh.Triangles[i]];
            MeshVertex b = mesh.Vertices[mesh.Triangles[i + 1]];
            MeshVertex c = mesh.Vertices[mesh.Triangles[i + 2]];
            Vector3 across = Vector3.Cross(
                b.Position - a.Position,
                c.Position - a.Position
            );
            Assert.True(across.Length() > 0f);
            Assert.True(Vector3.Dot(
                across,
                a.Normal + b.Normal + c.Normal
            ) > 0f);
        }
    }
}
