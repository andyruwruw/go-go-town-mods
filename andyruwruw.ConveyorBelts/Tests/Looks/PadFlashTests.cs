using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>The flash of a teleporter.</summary>
public sealed class PadFlashTests
{
    private const float Frame = 0.02f;

    private readonly PadFlash _flash = new();

    [Fact]
    public void NothingFlashesUntilAnItemComesOrGoes()
    {
        _flash.Move(
            7,
            Frame
        );
        _flash.Move(
            7,
            Frame
        );

        Assert.Equal(
            0f,
            _flash.Strength
        );
        Assert.False(_flash.IsWhite);
    }

    [Fact]
    public void AFlashStartsAtOnceAndFades()
    {
        _flash.Move(
            0,
            Frame
        );
        _flash.Move(
            1,
            Frame
        );
        Assert.Equal(
            1f,
            _flash.Strength
        );
        Assert.True(_flash.IsWhite);

        float before = 1f;
        for (float time = Frame; time < PadFlash.Seconds; time += Frame)
        {
            _flash.Move(
                1,
                Frame
            );
            Assert.True(_flash.Strength < before);
            before = _flash.Strength;
        }

        _flash.Move(
            1,
            Frame
        );
        Assert.Equal(
            0f,
            _flash.Strength
        );
        Assert.False(_flash.IsWhite);
    }

    [Fact]
    public void FastBeltsDoNotMakeItFlicker()
    {
        int flashes = 0;
        float before = 0f;
        for (int i = 0; i < 100; i++)
        {
            _flash.Move(
                i,
                0.1f
            );
            flashes += _flash.Strength > before ? 1 : 0;
            before = _flash.Strength;
        }

        Assert.InRange(
            flashes,
            10,
            25
        );
    }

    [Fact]
    public void RestEndsItAndForgetsWhatItSaw()
    {
        _flash.Move(
            0,
            Frame
        );
        _flash.Move(
            1,
            Frame
        );
        _flash.Rest();
        Assert.Equal(
            0f,
            _flash.Strength
        );

        _flash.Move(
            5,
            Frame
        );
        Assert.Equal(
            0f,
            _flash.Strength
        );
    }
}
