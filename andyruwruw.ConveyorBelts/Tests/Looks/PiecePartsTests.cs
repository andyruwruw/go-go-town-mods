using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>Parts are valid models that fit in their cell, and the pictures tell the pieces apart.</summary>
public sealed class PiecePartsTests
{
    public static IEnumerable<object[]> Looks => from kind in Enum.GetValues<BeltKind>()
                                                 from look in Enumerable.Range(
                                                     0,
                                                     Math.Min(
                                                         2,
                                                         PieceLooks.Count(kind)
                                                     )
                                                 )
                                                 select new object[] { kind, look };

    [Theory]
    [MemberData(nameof(Looks))]
    public void PartsAreValidAndFitInTheCell(
        BeltKind kind,
        int look
    )
    {
        foreach (PiecePart part in PieceParts.Fixed(
            kind,
            look
        ))
        {
            MeshCheck.IsValid(part.Model);
            Assert.All(
                part.Model.Vertices,
                vertex =>
                {
                    Assert.InRange(
                        vertex.Position.X,
                        -0.5f,
                        0.5f
                    );
                    Assert.InRange(
                        vertex.Position.Y,
                        0f,
                        BeltSizes.GateTop
                    );
                    Assert.InRange(
                        vertex.Position.Z,
                        -0.5f,
                        0.5f
                    );
                }
            );
        }
    }

    [Fact]
    public void TheBasketAndItsArmsAreValidAndFitInTheCell()
    {
        foreach (PiecePart part in PieceParts.Basket(PieceShaper.Alone(
            BeltKind.Stacker,
            0
        )))
        {
            MeshCheck.IsValid(part.Model);
            Assert.All(
                part.Model.Vertices,
                vertex =>
                {
                    Assert.InRange(
                        Math.Abs(vertex.Position.X),
                        0f,
                        0.5f
                    );
                    Assert.InRange(
                        Math.Abs(vertex.Position.Z + BasketFlip.HingeAt),
                        0f,
                        0.5f
                    );
                }
            );
        }
    }

    [Theory]
    [InlineData(new[] { 2 })]
    [InlineData(new[] { 1, 3 })]
    public void TheWallOfTheBasketIsOnlyLowerWhereItIsOpen(int[] openings)
    {
        for (int turns = 0; turns < DirectionMath.Count; turns++)
        {
            float wall = BasketFlip.WallAt(
                90f * turns,
                openings
            );
            if (openings.Contains(turns))
            {
                Assert.InRange(
                    wall,
                    0.5f,
                    0.8f
                );
            }
            else
            {
                Assert.Equal(
                    1f,
                    wall,
                    3
                );
            }
        }
    }

    [Fact]
    public void TeleportersLookTheSameFromAllSides()
    {
        Assert.All(
            PieceParts.Fixed(
                BeltKind.Teleporter,
                0
            ).Select(part => part.Model).Append(PieceParts.Pad()),
            model =>
            {
                float reach = model.Vertices.Max(vertex => vertex.Position.Z);
                Assert.Equal(
                    reach,
                    model.Vertices.Max(vertex => vertex.Position.X),
                    3
                );
                Assert.Equal(
                    -reach,
                    model.Vertices.Min(vertex => vertex.Position.Z),
                    3
                );
            }
        );
    }

    [Fact]
    public void TurnArrowsPointToTheMiddleAndLeaveRoomForEachOther()
    {
        MeshData arrow = PieceParts.TurnArrow();

        MeshCheck.IsValid(arrow);
        Assert.Equal(
            0f,
            arrow.Vertices.MinBy(vertex => vertex.Position.Z).Position.X,
            3
        );
        Assert.All(
            arrow.Vertices,
            vertex =>
            {
                Assert.InRange(
                    vertex.Position.Y,
                    BeltSizes.HubTop,
                    ItemPath.HubItems
                );
                Assert.InRange(
                    vertex.Position.Z,
                    Math.Abs(vertex.Position.X) + 0.02f,
                    0.37f
                );
            }
        );
    }

    [Fact]
    public void TheCraneIsValid()
    {
        Assert.All(
            CraneParts.Arm().Select(part => part.Model).Concat(new[]
            {
                CraneParts.Pole(),
                CraneParts.Trolley(),
                CraneParts.Rope(),
                CraneParts.Hub(),
                CraneParts.Finger(),
                CraneParts.Stopper(),
            }),
            MeshCheck.IsValid
        );
    }

    [Fact]
    public void TheArmReachesEveryPlaceOfTheClaw()
    {
        float tip = CraneParts.Arm().Max(part => part.Model.Vertices.Max(vertex => vertex.Position.Z));

        Assert.All(
            new[] { 0f, 0.65f },
            along => Assert.True(Vector2.Distance(
                new Vector2(
                    ClawArm.MastAt,
                    ClawArm.MastAt
                ),
                new Vector2(
                    0f,
                    along
                )
            ) < tip)
        );
    }

    [Fact]
    public void NothingGlowsThatCanNotGoDark()
    {
        Assert.All(
            Enum.GetValues<BeltKind>(),
            kind => Assert.DoesNotContain(
                PieceParts.Fixed(
                    kind,
                    0
                ),
                part => part.Color == PartColor.Glow
            )
        );
    }

    [Fact]
    public void TheSorterHasNoSignThatPointsAnywhere()
    {
        List<PiecePart> parts = PieceParts.Fixed(
            BeltKind.Sorter,
            0
        ).ToList();

        Assert.DoesNotContain(
            parts,
            part => part.Color == PartColor.Sign
        );
        Assert.All(
            parts,
            part => Assert.Equal(
                part.Model.Vertices.Max(vertex => vertex.Position.Z),
                -part.Model.Vertices.Min(vertex => vertex.Position.Z),
                3
            )
        );
    }

    [Fact]
    public void PicturesDifferEvenWithoutTheirColor()
    {
        BeltKind[] kinds = Enum.GetValues<BeltKind>().Except(new[] { BeltKind.Grabber, BeltKind.SmartGrabber }).ToArray();
        List<byte[]> pictures = kinds.Select(kind => PiecePicture.Paint(
            kind,
            0,
            new Vector3(
                200f,
                100f,
                50f
            )
        )).ToList();
        pictures.Add(PiecePicture.Paint(
            BeltKind.RotatingGrabber,
            1,
            new Vector3(
                200f,
                100f,
                50f
            )
        ));

        Assert.All(
            pictures,
            picture => Assert.Equal(
                PiecePicture.Size * PiecePicture.Size * 4,
                picture.Length
            )
        );
        Assert.Equal(
            pictures.Count,
            pictures.Select(Convert.ToBase64String).Distinct().Count()
        );
    }

    [Fact]
    public void PicturesHaveClearCornersAndASolidMiddle()
    {
        byte[] picture = PiecePicture.Paint(
            BeltKind.Teleporter,
            0,
            new Vector3(
                20f,
                100f,
                250f
            )
        );

        Assert.Equal(
            0,
            picture[3]
        );
        Assert.Equal(
            255,
            picture[(((PiecePicture.Size / 2 * PiecePicture.Size) + (PiecePicture.Size / 2)) * 4) + 3]
        );
    }
}
