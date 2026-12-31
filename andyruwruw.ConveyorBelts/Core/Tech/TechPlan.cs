using System;
using System.Collections.Generic;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The mod's packages and their EGO prices.
/// </summary>
public static class TechPlan
{
    /// <summary>
    /// The lowest EGO price the player can set, in percent of the usual one.
    /// </summary>
    public const int MinPercent = 10;

    /// <summary>
    /// The highest EGO price the player can set, in percent of the usual one.
    /// </summary>
    public const int MaxPercent = 300;

    /// <summary>
    /// The highest price of more pieces, as a multiple of the first one.
    /// </summary>
    public const int MaxMultiple = 2;

    /// <summary>
    /// The amount of EGO that changed prices are rounded to.
    /// </summary>
    private const int CostStep = 5;

    /// <summary>
    /// All packages, lowest tier first.
    /// </summary>
    public static IReadOnlyList<TechPackage> Packages { get; } = new[]
    {
        new TechPackage(
            "belts",
            1,
            70,
            10,
            "CONVEYOR BELTS",
            "Conveyors carry items forward. Grabbers also take them out of the building behind them.",
            BeltKind.Conveyor,
            BeltKind.Grabber
        ),
        new TechPackage(
            "sorting",
            2,
            100,
            10,
            "BELT SORTING",
            "Rotating grabbers turn corners. 3-way sorters send each item where you want it. Round robins merge belts in turn.",
            BeltKind.RotatingGrabber,
            BeltKind.Sorter,
            BeltKind.RoundRobin
        ),
        new TechPackage(
            "stacking",
            3,
            120,
            10,
            "BELT STACKING",
            "Stackers collect items into stacks, so a belt carries more. Splitters break stacks up again.",
            BeltKind.Stacker,
            BeltKind.Splitter
        ),
        new TechPackage(
            "smart",
            3,
            120,
            10,
            "SMART GRABBERS",
            "Grabbers that only take the items you choose.",
            BeltKind.SmartGrabber
        ),
        new TechPackage(
            "teleporters",
            8,
            300,
            30,
            "TELEPORTERS",
            "Pads that work in pairs of the same color. What goes into one comes out of the other, anywhere in town.",
            BeltKind.Teleporter
        ),
    };

    /// <summary>
    /// Returns how many of a piece come with its package, and with each purchase after that.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public static int Amount(BeltKind kind)
    {
        return kind == BeltKind.Conveyor ? 4 : 2;
    }

    /// <summary>
    /// Returns a percentage of the usual EGO price, never free.
    /// </summary>
    /// <param name="usual">The usual price.</param>
    /// <param name="percent">The player's setting.</param>
    public static int Scale(
        int usual,
        int percent
    )
    {
        int steps = (int)Math.Round(
            usual * (percent / 100.0) / CostStep,
            MidpointRounding.AwayFromZero
        );
        return percent == 100 ? usual : Math.Max(
            1,
            steps
        ) * CostStep;
    }
}
