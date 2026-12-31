using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>The picture of the group in the build menu, which has to fit between the game's own.</summary>
public sealed class MenuPictureTests
{
    private readonly byte[] _picture = MenuPicture.Paint();

    [Fact]
    public void PictureIsComplete()
    {
        Assert.Equal(
            MenuPicture.Size * MenuPicture.Size * 4,
            _picture.Length
        );
    }

    [Fact]
    public void NothingIsCutOff()
    {
        for (int i = 0; i < MenuPicture.Size; i++)
        {
            Assert.Equal(
                0,
                Alpha(
                    i,
                    MenuPicture.Size - 1
                )
            );
            Assert.Equal(
                0,
                Alpha(
                    MenuPicture.Size - 1,
                    i
                )
            );
            Assert.NotEqual(
                255,
                Alpha(
                    i,
                    0
                )
            );
        }
    }

    [Theory]
    [InlineData(98, 181, 249)]
    [InlineData(97, 63, 249)]
    [InlineData(128, 63, 255)]
    [InlineData(128, 78, 0)]
    [InlineData(128, 15, 0)]
    public void ArrowAndBeltHaveTheirColors(
        int x,
        int y,
        int red
    )
    {
        Assert.Equal(
            255,
            Alpha(
                x,
                y
            )
        );
        Assert.InRange(
            _picture[((y * MenuPicture.Size) + x) * 4],
            red - 12,
            red
        );
    }

    private int Alpha(
        int x,
        int y
    )
    {
        return _picture[(((y * MenuPicture.Size) + x) * 4) + 3];
    }
}
