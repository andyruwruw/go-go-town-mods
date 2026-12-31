using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// A part of a piece's model that shows what happens on the piece.
/// </summary>
public abstract class LivePart
{
    /// <summary>
    /// Creates the part of a kind of piece, or returns null when it has none.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="look">The meshes and materials.</param>
    /// <param name="parent">The object to put it in.</param>
    /// <param name="shape">The shape of the piece.</param>
    /// <param name="lookNumber">The number of the piece's look.</param>
    public static LivePart Create(
        BeltKind kind,
        BeltLook look,
        Transform parent,
        PieceShape shape,
        int lookNumber
    )
    {
        return kind switch
        {
            BeltKind.RoundRobin => new TurnLights(
                look,
                parent
            ),
            BeltKind.Stacker => new BasketPart(
                look,
                parent,
                shape
            ),
            BeltKind.Splitter => new ClawPart(
                look,
                parent
            ),
            BeltKind.Teleporter => new PadLight(
                look,
                parent,
                lookNumber
            ),
            _ => null,
        };
    }

    /// <summary>
    /// Fits the part to the shape of the piece.
    /// </summary>
    /// <param name="shape">The shape.</param>
    public virtual void Fit(PieceShape shape)
    {
    }

    /// <summary>
    /// Follows what happens on the piece.
    /// </summary>
    /// <param name="network">All pieces.</param>
    /// <param name="belt">The piece.</param>
    /// <param name="centre">The middle of the piece at its underside, in Unity's world.</param>
    /// <param name="items">The models of the items.</param>
    /// <param name="seconds">Seconds since the last time.</param>
    public abstract void Move(
        BeltNetwork network,
        Belt belt,
        Vector3 centre,
        BeltRenderer items,
        float seconds
    );

    /// <summary>
    /// Puts the part to rest at once.
    /// </summary>
    public abstract void Rest();
}
