using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The shape of one side of a piece.
/// </summary>
public readonly struct SideShape : IEquatable<SideShape>
{
    /// <summary>
    /// Creates the shape of a side.
    /// </summary>
    /// <param name="end">How the piece ends there.</param>
    /// <param name="reach">How far it reaches from its middle, in cells.</param>
    /// <param name="isGrabbedFrom">True when a grabber takes items there that would not come by themselves.</param>
    /// <param name="leadsToGate">True when the next piece has a gate there.</param>
    public SideShape(
        SideEnd end,
        float reach,
        bool isGrabbedFrom = false,
        bool leadsToGate = false
    )
    {
        End = end;
        Reach = reach;
        IsGrabbedFrom = isGrabbedFrom;
        LeadsToGate = leadsToGate;
    }

    /// <summary>
    /// How the piece ends there.
    /// </summary>
    public SideEnd End { get; }

    /// <summary>
    /// How far it reaches from its middle, in cells.
    /// </summary>
    public float Reach { get; }

    /// <summary>
    /// True when a grabber takes items there that would not come by themselves: from a belt that leads elsewhere.
    /// </summary>
    public bool IsGrabbedFrom { get; }

    /// <summary>
    /// True when the next piece has a gate there that the items go through.
    /// </summary>
    public bool LeadsToGate { get; }

    /// <summary>
    /// True when a belt runs out to this side.
    /// </summary>
    public bool HasBelt => End != SideEnd.Closed && End != SideEnd.Open;

    /// <summary>
    /// Returns true when both shapes look the same.
    /// </summary>
    /// <param name="other">The other shape.</param>
    public bool Equals(SideShape other)
    {
        return End == other.End
            && Reach == other.Reach
            && IsGrabbedFrom == other.IsGrabbedFrom
            && LeadsToGate == other.LeadsToGate;
    }

    /// <summary>
    /// Returns true when the other object is a shape that looks the same.
    /// </summary>
    /// <param name="obj">The other object, or null.</param>
    public override bool Equals(object obj)
    {
        return obj is SideShape other && Equals(other);
    }

    /// <summary>
    /// Returns the same number for equal shapes.
    /// </summary>
    public override int GetHashCode()
    {
        return HashCode.Combine(
            (int)End,
            Reach,
            IsGrabbedFrom,
            LeadsToGate
        );
    }
}
