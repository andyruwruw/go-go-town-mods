using System.Collections.Generic;
using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// The arrows on a round robin, one from each side that belts can come from. The one whose turn it is lights up.
/// </summary>
public sealed class TurnLights : LivePart
{
    /// <summary>
    /// Both versions of each arrow by side, as quarter turns from the front to the right. Only one of them has a mesh.
    /// </summary>
    private readonly Dictionary<int, (MeshFilter Dark, MeshFilter Lit)> _arrows = new();

    /// <summary>
    /// The mesh of an arrow.
    /// </summary>
    private readonly Mesh _arrow;

    /// <summary>
    /// The side of the arrow that is lit, or null.
    /// </summary>
    private int? _lit;

    /// <summary>
    /// Creates the arrows, all dark.
    /// </summary>
    /// <param name="look">The meshes and materials.</param>
    /// <param name="parent">The object to put them in.</param>
    public TurnLights(
        BeltLook look,
        Transform parent
    )
    {
        _arrow = look.MeshOf(
            "Turn arrow",
            PieceParts.TurnArrow
        );
        for (int turns = 1; turns < DirectionMath.Count; turns++)
        {
            MeshFilter dark = Add(
                look,
                parent,
                PartColor.Plate,
                turns
            );
            dark.sharedMesh = _arrow;
            _arrows.Add(
                turns,
                (dark, Add(
                    look,
                    parent,
                    PartColor.Glow,
                    turns
                ))
            );
        }
    }

    /// <summary>
    /// Adds one version of an arrow, without a mesh.
    /// </summary>
    /// <param name="look">The meshes and materials.</param>
    /// <param name="parent">The object to put it in.</param>
    /// <param name="color">Its colour.</param>
    /// <param name="turns">Its side.</param>
    private static MeshFilter Add(
        BeltLook look,
        Transform parent,
        PartColor color,
        int turns
    )
    {
        MeshFilter arrow = BeltLook.AddPart(
            parent,
            $"Arrow {turns} {color}",
            look.MaterialOf(
                color,
                BeltKind.RoundRobin,
                0
            )
        );
        arrow.transform.localRotation = Quaternion.Euler(
            0f,
            90f * turns,
            0f
        );
        return arrow;
    }

    /// <summary>
    /// Lights the arrow of the belt whose turn it is.
    /// </summary>
    /// <param name="network">All pieces.</param>
    /// <param name="belt">The piece.</param>
    /// <param name="centre">The middle of the piece at its underside, in Unity's world.</param>
    /// <param name="items">The models of the items.</param>
    /// <param name="seconds">Seconds since the last time.</param>
    public override void Move(
        BeltNetwork network,
        Belt belt,
        Vector3 centre,
        BeltRenderer items,
        float seconds
    )
    {
        Light(network.NextFeeder(belt)?.TurnsFrom(belt.Facing));
    }

    /// <summary>
    /// Turns all arrows dark.
    /// </summary>
    public override void Rest()
    {
        Light(null);
    }

    /// <summary>
    /// Lights one arrow and turns the others dark.
    /// </summary>
    /// <param name="lit">Its side, or null for none.</param>
    private void Light(int? lit)
    {
        if (lit == _lit)
        {
            return;
        }

        _lit = lit;
        foreach ((int turns, (MeshFilter dark, MeshFilter light)) in _arrows)
        {
            dark.sharedMesh = turns == lit ? null : _arrow;
            light.sharedMesh = turns == lit ? _arrow : null;
        }
    }
}
