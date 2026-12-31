using System.Collections.Generic;
using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// The gate on one side of a piece's model, with rubber flaps that hang down on the items that pass.
/// </summary>
public sealed class GateParts
{
    /// <summary>
    /// The meshes and materials.
    /// </summary>
    private readonly BeltLook _look;

    /// <summary>
    /// The posts and the top.
    /// </summary>
    private readonly MeshFilter _frame;

    /// <summary>
    /// The flaps.
    /// </summary>
    private readonly MeshFilter _flaps;

    /// <summary>
    /// How the flaps hang.
    /// </summary>
    private readonly FlapCurtain _curtain = new();

    /// <summary>
    /// True while the flaps show their mesh for hanging straight down.
    /// </summary>
    private bool _isResting;

    /// <summary>
    /// The mesh of the flaps while they move, or null.
    /// </summary>
    private FlapMesh _moving;

    /// <summary>
    /// Creates a gate that is not shown yet.
    /// </summary>
    /// <param name="look">The meshes and materials.</param>
    /// <param name="parent">The object to put it in.</param>
    /// <param name="material">The material of the posts and the top.</param>
    public GateParts(
        BeltLook look,
        Transform parent,
        Material material
    )
    {
        _look = look;
        _frame = BeltLook.AddPart(
            parent,
            "Gate",
            material
        );
        _flaps = BeltLook.AddPart(
            _frame.transform,
            "Flaps",
            look.Rubber
        );
        _flaps.transform.localPosition = new Vector3(
            0f,
            0f,
            -BeltSizes.GateDepth / 2f
        );
    }

    /// <summary>
    /// True while the piece has this gate.
    /// </summary>
    public bool IsShown { get; private set; }

    /// <summary>
    /// The object of the gate. Its origin is on the floor below the middle of its outer edge.
    /// </summary>
    public Transform Object => _frame.transform;

    /// <summary>
    /// Shows the gate.
    /// </summary>
    /// <param name="mesh">The mesh of the posts and the top.</param>
    /// <param name="position">The middle of its outer edge, seen from the middle of the piece.</param>
    /// <param name="turn">The turn from the front of the piece to the side of the gate.</param>
    public void Show(
        Mesh mesh,
        Vector3 position,
        Quaternion turn
    )
    {
        IsShown = true;
        _frame.sharedMesh = mesh;
        _frame.transform.localPosition = position;
        _frame.transform.localRotation = turn;
        Rest();
    }

    /// <summary>
    /// Hides the gate.
    /// </summary>
    public void Hide()
    {
        IsShown = false;
        _isResting = false;
        _frame.sharedMesh = null;
        Release();
        _flaps.sharedMesh = null;
    }

    /// <summary>
    /// Moves the flaps.
    /// </summary>
    /// <param name="seconds">Seconds since the last time.</param>
    /// <param name="things">The items near them.</param>
    public void Move(
        float seconds,
        IReadOnlyList<FlapThing> things
    )
    {
        _curtain.Move(
            seconds,
            things
        );
        if (_curtain.IsResting)
        {
            Rest();
            return;
        }

        if (_moving == null)
        {
            _isResting = false;
            _moving = _look.BorrowFlaps();
            _flaps.sharedMesh = _moving.Mesh;
        }

        _moving.Show(_curtain);
    }

    /// <summary>
    /// Lets the flaps hang straight down at once.
    /// </summary>
    public void Rest()
    {
        if (IsShown && !_isResting)
        {
            _isResting = true;
            Release();
            _flaps.sharedMesh = _look.MeshOf(
                "Flaps",
                new FlapCurtain().ToMesh
            );
        }
    }

    /// <summary>
    /// Gives the mesh of moving flaps back. This also works after the game has destroyed the model.
    /// </summary>
    public void Release()
    {
        _curtain.Rest();
        if (_moving != null)
        {
            _look.Return(_moving);
            _moving = null;
        }
    }
}
