using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// The colours that tell the pieces apart, in models and icons.
/// </summary>
public static class PieceColors
{
    /// <summary>
    /// The colours of teleporters by look, <see cref="PieceLooks.TeleporterColors"/> in total. Towns store the position
    /// in this list, so only ever add colours at the end.
    /// </summary>
    private static readonly Color32[] Teleporters =
    {
        Rgb(0x2F80ED),
        Rgb(0xF2994A),
        Rgb(0x27AE60),
        Rgb(0xEB5BA6),
        Rgb(0xF2D544),
        Rgb(0x8E44D6),
        Rgb(0xE03A3A),
        Rgb(0x4FD8E0),
        Rgb(0xA6E05A),
        Rgb(0x8A5A34),
        Rgb(0xF5F5F5),
        Rgb(0x15171C),
    };

    /// <summary>
    /// Returns the colour of a piece.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="look">The number of its look.</param>
    public static Color32 Of(
        BeltKind kind,
        int look
    )
    {
        return kind switch
        {
            BeltKind.Grabber => Rgb(0xF29E33),
            BeltKind.RotatingGrabber => Rgb(0xA673E6),
            BeltKind.SmartGrabber => Rgb(0x59A6F2),
            BeltKind.Sorter => Rgb(0x33BFB3),
            BeltKind.RoundRobin => Rgb(0xF5D04C),
            BeltKind.Stacker => Rgb(0x73BF4D),
            BeltKind.Splitter => Rgb(0xE66680),
            BeltKind.Teleporter => Teleporters[look],
            _ => Rgb(0x8A93A3),
        };
    }

    /// <summary>
    /// Returns the colour of a part of a piece.
    /// </summary>
    /// <param name="color">Which colour the part has.</param>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="look">The number of its look.</param>
    public static Color32 Of(
        PartColor color,
        BeltKind kind,
        int look
    )
    {
        return color switch
        {
            PartColor.Frame => Rgb(0x454A59),
            PartColor.Plate => Rgb(0x969EAC),
            PartColor.Sign => Rgb(0xEDF0F5),
            PartColor.Straw => Rgb(0xE0B270),
            PartColor.DarkStraw => Rgb(0xBE8C50),
            _ => Of(
                kind,
                look
            ),
        };
    }

    /// <summary>
    /// Returns the colour of the light of a piece.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="look">The number of its look.</param>
    /// <param name="white">How much white is in it, from 0 to 1.</param>
    public static Color GlowOf(
        BeltKind kind,
        int look,
        float white
    )
    {
        return Color.Lerp(
            Of(
                kind,
                look
            ),
            Color.white,
            white
        );
    }

    /// <summary>
    /// Returns a colour from its usual notation.
    /// </summary>
    /// <param name="value">Red, green, and blue as one hexadecimal number.</param>
    private static Color32 Rgb(int value)
    {
        return new Color32(
            (byte)(value >> 16),
            (byte)(value >> 8),
            (byte)value,
            255
        );
    }
}
