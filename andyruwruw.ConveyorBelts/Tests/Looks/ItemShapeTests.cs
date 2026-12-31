using System.Numerics;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>Shapes know how high an item is at every place.</summary>
public sealed class ItemShapeTests
{
    [Fact]
    public void ABoxIsAsHighEverywhere()
    {
        ItemShape box = ItemShape.Box(
            new Vector3(
                -0.2f,
                0f,
                -0.1f
            ),
            new Vector3(
                0.2f,
                0.3f,
                0.1f
            )
        );

        Assert.Equal(
            0.2f,
            box.Radius,
            4
        );
        Assert.Equal(
            0.3f,
            box.TopAt(
                0f,
                0f
            ),
            4
        );
        Assert.Equal(
            0.3f,
            box.TopAt(
                -0.19f,
                0.09f
            ),
            4
        );
        Assert.True(box.TopAt(
            0f,
            0.15f
        ) < 0f);
        Assert.True(box.TopAt(
            0.3f,
            0f
        ) < 0f);
    }

    [Fact]
    public void ARampRisesEvenly()
    {
        Vector3[] corners =
        {
            new(
                -0.2f,
                0f,
                -0.2f
            ),
            new(
                -0.2f,
                0f,
                0.2f
            ),
            new(
                0.2f,
                0.4f,
                0.2f
            ),
            new(
                0.2f,
                0.4f,
                -0.2f
            ),
        };
        ItemShape ramp = new(
            corners,
            new[] { 0, 1, 2, 0, 2, 3 }
        );

        for (float x = -0.18f; x < 0.18f; x += 0.03f)
        {
            Assert.InRange(
                ramp.TopAt(
                    x,
                    0.05f
                ),
                x + 0.2f - 0.02f,
                x + 0.2f + 0.02f
            );
        }
    }

    [Fact]
    public void HugeItemsAreCutOffAndTinyOnesStillCount()
    {
        Assert.InRange(
            ItemShape.Box(
                new Vector3(-3f),
                new Vector3(3f)
            ).Radius,
            0.5f,
            1f
        );
        Assert.Equal(
            0.01f,
            ItemShape.Box(
                new Vector3(-0.01f),
                new Vector3(0.01f)
            ).TopAt(
                0f,
                0f
            ),
            4
        );
    }
}
