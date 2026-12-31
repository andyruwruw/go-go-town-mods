using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// The basket of a stacker, which its arms lift and tip over to let a stack out.
/// </summary>
public sealed class BasketPart : LivePart
{
    /// <summary>
    /// How far it is tipped.
    /// </summary>
    private readonly BasketSwing _swing = new();

    /// <summary>
    /// The meshes and materials.
    /// </summary>
    private readonly BeltLook _look;

    /// <summary>
    /// The parts of the basket, in the order of <see cref="PieceParts.Basket"/>.
    /// </summary>
    private readonly List<MeshFilter> _parts;

    /// <summary>
    /// The object that holds the basket, at its hinge.
    /// </summary>
    private readonly Transform _basket;

    /// <summary>
    /// The angle it is shown at, in degrees.
    /// </summary>
    private float _degrees;

    /// <summary>
    /// Creates it at rest.
    /// </summary>
    /// <param name="look">The meshes and materials.</param>
    /// <param name="parent">The object to put it in.</param>
    /// <param name="shape">The shape of the piece.</param>
    public BasketPart(
        BeltLook look,
        Transform parent,
        PieceShape shape
    )
    {
        _look = look;
        _basket = new GameObject("Basket").transform;
        _basket.SetParent(
            parent,
            false
        );
        _basket.localPosition = new Vector3(
            0f,
            BasketFlip.HingeHeight,
            BasketFlip.HingeAt
        );
        _parts = PieceParts.Basket(shape).Select(part => BeltLook.AddPart(
            _basket,
            $"Basket {part.Color}",
            look.MaterialOf(
                part.Color,
                BeltKind.Stacker,
                0
            )
        )).ToList();
    }

    /// <summary>
    /// Lowers the wall where belts lead in.
    /// </summary>
    /// <param name="shape">The shape of the piece.</param>
    public override void Fit(PieceShape shape)
    {
        for (int i = 0; i < _parts.Count; i++)
        {
            int number = i;
            _parts[i].sharedMesh = _look.MeshOf(
                ("Basket", shape, number),
                () => PieceParts.Basket(shape).ElementAt(number).Model
            );
        }
    }

    /// <summary>
    /// Tips the basket with the stack that leaves it.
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
        _swing.Move(
            network,
            belt,
            seconds
        );
        Show();
    }

    /// <summary>
    /// Sets the basket down at once.
    /// </summary>
    public override void Rest()
    {
        _swing.Rest();
        Show();
    }

    /// <summary>
    /// Turns the model to where the basket is, unless it is there already.
    /// </summary>
    private void Show()
    {
        if (_degrees != _swing.Degrees)
        {
            _degrees = _swing.Degrees;
            _basket.localRotation = Quaternion.Euler(
                _degrees,
                0f,
                0f
            );
        }
    }
}
