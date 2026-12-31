using System;
using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>The models have valid triangles that face outwards, the right size, and arrows that run on.</summary>
public sealed class PieceMeshesTests
{
    public static IEnumerable<object[]> Ends => Enum.GetValues<SideEnd>().Select(end => new object[] { end });

    /// <summary>Returns a shape that is closed everywhere but on one side.</summary>
    private static PieceShape With(
        int turns,
        SideEnd end
    )
    {
        float reach = end switch
        {
            SideEnd.Round => BeltSizes.RoundReach,
            SideEnd.Straight => BeltSizes.StraightReach,
            SideEnd.Joined => BeltSizes.JoinedReach,
            SideEnd.Hub => BeltSizes.HubReach,
            SideEnd.Building => 0.62f,
            _ => BeltSizes.HalfRails,
        };
        return new PieceShape(Enumerable.Range(
            0,
            4
        ).Select(side => side == turns
            ? new SideShape(
                end,
                reach
            )
            : new SideShape(
                SideEnd.Closed,
                BeltSizes.HalfRails
            )));
    }

    [Theory]
    [MemberData(nameof(Ends))]
    public void BeltAndRailsAreValidForEveryEnd(SideEnd end)
    {
        for (int turns = 0; turns < 4; turns++)
        {
            PieceShape shape = With(
                turns,
                end
            );
            foreach (PieceMiddle middle in Enum.GetValues<PieceMiddle>())
            {
                MeshData belt = PieceMeshes.Belt(
                    shape,
                    middle
                );
                Assert.Equal(
                    middle == PieceMiddle.Round,
                    belt == null
                );
                if (middle == PieceMiddle.Belt || (middle == PieceMiddle.Plate && end is not SideEnd.Open and not SideEnd.Closed))
                {
                    MeshCheck.IsValid(belt);
                }

                if (middle != PieceMiddle.Round || end is SideEnd.Joined or SideEnd.Hub or SideEnd.Building)
                {
                    MeshCheck.IsValid(PieceMeshes.Rails(
                        shape,
                        middle
                    ));
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Ends))]
    public void AStandReachesTheFloorAndStaysUnderTheBelt(SideEnd end)
    {
        for (int turns = 0; turns < 12; turns++)
        {
            MeshData stand = PieceMeshes.Stand(
                With(
                    turns % 4,
                    end
                ),
                0.2f,
                (PieceMiddle)(turns / 4)
            );
            MeshCheck.IsValid(stand);
            Assert.InRange(
                stand.Vertices.Min(vertex => vertex.Position.Y),
                -0.25f,
                -0.2f
            );
            Assert.InRange(
                stand.Vertices.Max(vertex => vertex.Position.Y),
                0f,
                BeltSizes.Axle
            );
        }
    }

    [Fact]
    public void GatesAndParcelsAreValid()
    {
        MeshCheck.IsValid(PieceMeshes.Gate());
        MeshCheck.IsValid(PieceMeshes.Parcel(0.25f));
    }

    [Fact]
    public void TheMiddleOfAPlateHasNoBelt()
    {
        MeshData belt = PieceMeshes.Belt(
            With(
                0,
                SideEnd.Straight
            ),
            PieceMiddle.Plate
        );

        Assert.All(
            belt.Vertices,
            vertex => Assert.True(vertex.Position.Z >= BeltSizes.HalfBelt - 0.001f)
        );
    }

    [Fact]
    public void RoundEndLoopsUnderTheBelt()
    {
        MeshData belt = PieceMeshes.Belt(
            With(
                0,
                SideEnd.Round
            ),
            PieceMiddle.Belt
        );

        Assert.Contains(
            belt.Vertices,
            vertex => vertex.Normal.Y < -0.99f
        );
        Assert.Contains(
            belt.Vertices,
            vertex => vertex.Normal.Z > 0.99f
        );
        Assert.InRange(
            belt.Vertices.Min(vertex => vertex.Position.Y),
            0.01f,
            BeltSizes.Axle
        );
        Assert.InRange(
            belt.Vertices.Max(vertex => vertex.Position.Z),
            0.4f,
            BeltSizes.RoundReach
        );
    }

    [Theory]
    [InlineData(SideEnd.Straight, BeltSizes.StraightReach)]
    [InlineData(SideEnd.Joined, BeltSizes.JoinedReach)]
    [InlineData(SideEnd.Hub, BeltSizes.HubReach)]
    public void BeltEndsExactlyWhereTheNextOneStarts(
        SideEnd end,
        float reach
    )
    {
        Assert.Equal(
            reach,
            PieceMeshes.Belt(
                With(
                    0,
                    end
                ),
                PieceMiddle.Belt
            ).Vertices.Max(vertex => vertex.Position.Z),
            4
        );
    }

    [Fact]
    public void ArrowsRunOnFromCellToCell()
    {
        MeshData belt = PieceMeshes.Belt(
            new PieceShape(new[]
            {
                new SideShape(
                    SideEnd.Straight,
                    BeltSizes.StraightReach
                ),
                new SideShape(
                    SideEnd.Closed,
                    BeltSizes.HalfRails
                ),
                new SideShape(
                    SideEnd.Straight,
                    BeltSizes.StraightReach
                ),
                new SideShape(
                    SideEnd.Closed,
                    BeltSizes.HalfRails
                ),
            }),
            PieceMiddle.Belt
        );

        Assert.All(
            belt.Vertices,
            vertex =>
            {
                Assert.Equal(
                    vertex.Position.Z + 0.5f,
                    vertex.Texture.Y,
                    4
                );
                Assert.Equal(
                    (vertex.Position.X / (2f * BeltSizes.HalfBelt)) + 0.5f,
                    vertex.Texture.X,
                    4
                );
            }
        );
    }

    [Fact]
    public void ArrowsOnASideArmPointOutwards()
    {
        MeshData belt = PieceMeshes.Belt(
            With(
                1,
                SideEnd.Straight
            ),
            PieceMiddle.Belt
        );
        MeshVertex near = belt.Vertices.Where(vertex => vertex.Position.X >= BeltSizes.HalfBelt - 0.001f).MinBy(vertex => vertex.Position.X);
        MeshVertex far = belt.Vertices.MaxBy(vertex => vertex.Position.X);

        Assert.Equal(
            BeltSizes.StraightReach,
            far.Position.X,
            4
        );
        Assert.True(far.Texture.Y > near.Texture.Y - 0.001f);
    }

    [Fact]
    public void BeltPictureRepeatsWithoutASeam()
    {
        byte[] picture = BeltPicture.Draw();

        Assert.Equal(
            BeltPicture.Width * BeltPicture.Height * 4,
            picture.Length
        );
        int last = (BeltPicture.Height - 1) * BeltPicture.Width * 4;
        for (int i = 0; i < BeltPicture.Width * 4; i++)
        {
            Assert.InRange(
                picture[last + i] - picture[i],
                -24,
                24
            );
        }
    }

    [Fact]
    public void BeltPictureHasOneArrowOnTheMiddleLine()
    {
        byte[] picture = BeltPicture.Draw();
        List<int> bright = Enumerable.Range(
            0,
            BeltPicture.Height
        )
            .Where(row => picture[((row * BeltPicture.Width) + (BeltPicture.Width / 2)) * 4] > 200)
            .ToList();

        Assert.InRange(
            bright.Count,
            20,
            80
        );
        Assert.Equal(
            bright.Count - 1,
            bright[^1] - bright[0]
        );
    }
}
