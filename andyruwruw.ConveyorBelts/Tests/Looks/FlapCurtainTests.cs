using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>Flaps close the gate, lie on the real shape of what passes, and hang down again.</summary>
public sealed class FlapCurtainTests
{
    private const float Frame = 1f / 60f;

    /// <summary>A thin post, 0.1 wide and 0.35 high.</summary>
    private static readonly ItemShape Post = ItemShape.Box(
        new Vector3(
            -0.05f,
            0f,
            -0.05f
        ),
        new Vector3(
            0.05f,
            0.35f,
            0.05f
        )
    );

    /// <summary>A flat box as wide as the belt.</summary>
    private static readonly ItemShape Slab = ItemShape.Box(
        new Vector3(
            -0.28f,
            0f,
            -0.28f
        ),
        new Vector3(
            0.28f,
            0.1f,
            0.28f
        )
    );

    /// <summary>Moves a thing through a curtain up to a place.</summary>
    private static FlapCurtain Pass(
        ItemShape shape,
        float right,
        float outwards
    )
    {
        var curtain = new FlapCurtain();
        for (float z = -0.6f; z <= outwards; z += Frame)
        {
            curtain.Move(
                Frame,
                new[]
                {
                    Thing(
                        shape,
                        right,
                        z
                    ),
                }
            );
        }

        return curtain;
    }

    private static FlapThing Thing(
        ItemShape shape,
        float right,
        float outwards,
        float height = BeltSizes.Surface
    )
    {
        return new FlapThing
        {
            Shape = shape,
            Place = new Vector3(
                right,
                height,
                outwards
            ),
        };
    }

    private static bool IsCovered(
        MeshData mesh,
        float x
    )
    {
        IEnumerable<float[]> triangles = mesh.Triangles.Select(corner => mesh.Vertices[corner].Position.X).Chunk(3);
        return triangles.Any(corners => corners.Min() <= x && corners.Max() >= x);
    }

    private static float FarthestOut(
        MeshData mesh,
        float x
    )
    {
        return mesh.Vertices.Where(vertex => Math.Abs(vertex.Position.X - x) < 0.07f).Max(vertex => Math.Abs(vertex.Position.Z));
    }

    private static float Lowest(MeshData mesh)
    {
        return mesh.Vertices.Where(vertex => Math.Abs(vertex.Position.X) < 0.1f).Min(vertex => vertex.Position.Y);
    }

    [Fact]
    public void ClosesTheWholeGateAtRest()
    {
        MeshData mesh = new FlapCurtain().ToMesh();

        MeshCheck.IsValid(mesh);
        Assert.Equal(
            FlapCurtain.Corners,
            mesh.Vertices.Count
        );
        for (float x = -0.34f; x <= 0.34f; x += 0.005f)
        {
            Assert.True(
                IsCovered(
                    mesh,
                    x
                ),
                $"There is a gap at {x}."
            );
        }

        Assert.InRange(
            mesh.Vertices.Min(vertex => vertex.Position.Y),
            BeltSizes.Surface,
            BeltSizes.Surface + 0.03f
        );
        Assert.True(mesh.Vertices.Max(vertex => vertex.Position.Y) >= BeltSizes.GateBottom);
    }

    [Fact]
    public void SleepsUntilSomethingIsNear()
    {
        var curtain = new FlapCurtain();

        curtain.Move(
            Frame,
            Array.Empty<FlapThing>()
        );
        curtain.Move(
            Frame,
            new[]
            {
                Thing(
                    Slab,
                    0f,
                    -0.9f
                ),
            }
        );
        curtain.Move(
            Frame,
            new[]
            {
                Thing(
                    Slab,
                    0f,
                    0f,
                    height: 0.8f
                ),
            }
        );
        Assert.True(curtain.IsResting);

        curtain.Move(
            Frame,
            new[]
            {
                Thing(
                    Slab,
                    0f,
                    -0.25f
                ),
            }
        );
        Assert.False(curtain.IsResting);
    }

    [Fact]
    public void OnlyTheFlapsThatAreTouchedMove()
    {
        MeshData mesh = Pass(
            Post,
            0f,
            0.1f
        ).ToMesh();

        Assert.True(FarthestOut(
            mesh,
            0.05f
        ) > 0.05f);
        Assert.InRange(
            FarthestOut(
                mesh,
                -0.3f
            ),
            -0.03f,
            0.03f
        );
        Assert.InRange(
            FarthestOut(
                mesh,
                0.3f
            ),
            -0.03f,
            0.03f
        );
    }

    [Fact]
    public void HighItemsLiftFlapsHigherThanFlatOnes()
    {
        ItemShape tall = ItemShape.Box(
            new Vector3(
                -0.28f,
                0f,
                -0.28f
            ),
            new Vector3(
                0.28f,
                0.35f,
                0.28f
            )
        );

        Assert.True(Lowest(Pass(
            tall,
            0f,
            0f
        ).ToMesh()) > Lowest(Pass(
            Slab,
            0f,
            0f
        ).ToMesh()) + 0.05f);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(3f)]
    [InlineData(-1f)]
    public void FlapsStayOutsideOfItemsAndAboveTheBelt(float speed)
    {
        ItemShape box = ItemShape.Box(
            new Vector3(
                -0.2f,
                0f,
                -0.2f
            ),
            new Vector3(
                0.2f,
                0.3f,
                0.2f
            )
        );
        var curtain = new FlapCurtain();
        for (float way = -0.6f; way < 0.8f; way += Math.Abs(speed) * Frame)
        {
            FlapThing thing = Thing(
                box,
                0f,
                way * Math.Sign(speed)
            );
            curtain.Move(
                Frame,
                new[] { thing }
            );
            foreach (MeshVertex vertex in curtain.ToMesh().Vertices)
            {
                Vector3 place = vertex.Position;
                Assert.True(place.Y > BeltSizes.Surface);
                bool isInside = Math.Abs(place.X) < 0.17f && Math.Abs(place.Z - thing.Place.Z) < 0.13f && place.Y < BeltSizes.Surface + 0.24f;
                Assert.False(
                    isInside,
                    $"A flap is in the box at {place} while the box is at {thing.Place.Z}."
                );
            }
        }
    }

    [Fact]
    public void FlapsLieDownLimply()
    {
        ItemShape box = ItemShape.Box(
            new Vector3(
                -0.28f,
                0f,
                -0.28f
            ),
            new Vector3(
                0.28f,
                0.2f,
                0.28f
            )
        );

        float highest = Pass(
            box,
            0f,
            0.2f
        ).ToMesh().Vertices.Where(vertex => vertex.Position.Z > 0.2f).Max(vertex => vertex.Position.Y);

        Assert.InRange(
            highest,
            BeltSizes.Surface + 0.19f,
            BeltSizes.Surface + 0.23f
        );
    }

    [Fact]
    public void HangsStraightDownAgain()
    {
        FlapCurtain curtain = Pass(
            Slab,
            0f,
            0.7f
        );

        for (float time = 0f; time < 4f; time += Frame)
        {
            curtain.Move(
                Frame,
                Array.Empty<FlapThing>()
            );
        }

        Assert.True(curtain.IsResting);
    }

    [Fact]
    public void StaysValidWhileItMovesAndAfterALongPause()
    {
        FlapCurtain curtain = Pass(
            Slab,
            0.1f,
            0.2f
        );
        MeshCheck.IsValid(curtain.ToMesh());

        curtain.Move(
            20f,
            new[]
            {
                Thing(
                    Slab,
                    0.1f,
                    0.2f
                ),
            }
        );
        MeshCheck.IsValid(curtain.ToMesh());
    }

    [Fact]
    public void ThingsKeepTheirDirectionAtEveryGate()
    {
        ItemShape corner = ItemShape.Box(
            new Vector3(
                0.1f,
                0f,
                0.2f
            ),
            new Vector3(
                0.12f,
                0.3f,
                0.22f
            )
        );
        (float Right, float Outwards)[] places = { (0.11f, 0.21f), (-0.21f, 0.11f), (-0.11f, -0.21f), (0.21f, -0.11f) };
        for (int turns = 0; turns < 4; turns++)
        {
            var thing = new FlapThing
            {
                Shape = corner,
                Turns = turns,
                Place = Vector3.Zero,
                Pile = 0.5f,
            };
            Assert.Equal(
                0.8f,
                thing.TopAt(
                    places[turns].Right,
                    places[turns].Outwards
                ),
                3
            );
            Assert.True(thing.TopAt(
                -places[turns].Right,
                -places[turns].Outwards
            ) < 0f);
        }
    }
}
