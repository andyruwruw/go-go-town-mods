using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// The model of one piece, which can change its shape.
///
/// The game lists the parts of a model when it gets it, so all of them exist from the start and stay active. A part
/// that is not needed has no mesh.
/// </summary>
public sealed class PieceModel
{
    /// <summary>
    /// The object the game places, in the middle of the cell on the floor.
    /// </summary>
    private readonly GameObject _root;

    /// <summary>
    /// The object that holds all parts. It is higher than the floor when connected pieces are.
    /// </summary>
    private readonly Transform _body;

    /// <summary>
    /// The meshes and materials.
    /// </summary>
    private readonly BeltLook _look;

    /// <summary>
    /// The shape without neighbours.
    /// </summary>
    private readonly PieceShape _alone;

    /// <summary>
    /// The rails.
    /// </summary>
    private readonly MeshFilter _rails;

    /// <summary>
    /// The belt.
    /// </summary>
    private readonly MeshFilter _belt;

    /// <summary>
    /// The support under a lifted piece.
    /// </summary>
    private readonly MeshFilter _stand;

    /// <summary>
    /// The gates by side, as quarter turns from the front to the right.
    /// </summary>
    private readonly Dictionary<int, GateParts> _gates = new();

    /// <summary>
    /// The part that shows what happens on the piece, or null.
    /// </summary>
    private readonly LivePart _live;

    /// <summary>
    /// The shape it has now.
    /// </summary>
    private PieceShape _shape;

    /// <summary>
    /// How far it is lifted now, in cells.
    /// </summary>
    private float _lift;

    /// <summary>
    /// Creates the parts, in the shape of a piece without neighbours.
    /// </summary>
    /// <param name="look">The meshes and materials.</param>
    /// <param name="root">The object to put them in.</param>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="lookNumber">The number of the piece's look.</param>
    public PieceModel(
        BeltLook look,
        GameObject root,
        BeltKind kind,
        int lookNumber
    )
    {
        _look = look;
        _root = root;
        Kind = kind;
        _alone = PieceShaper.Alone(
            kind,
            lookNumber
        );
        Material frame = look.MaterialOf(
            PartColor.Frame,
            kind,
            lookNumber
        );
        _body = new GameObject("Body").transform;
        _body.SetParent(
            root.transform,
            false
        );
        _stand = BeltLook.AddPart(
            _body,
            "Stand",
            frame
        );
        _rails = BeltLook.AddPart(
            _body,
            "Rails",
            frame
        );
        _belt = BeltLook.AddPart(
            _body,
            "Belt",
            look.BeltOf(kind)
        );
        look.AddParts(
            _body,
            "Fixed",
            PieceParts.Fixed(
                kind,
                lookNumber
            ),
            kind,
            lookNumber
        );
        _live = LivePart.Create(
            kind,
            look,
            _body,
            _alone,
            lookNumber
        );
        foreach (int turns in PieceShaper.GateSides(
            kind,
            lookNumber
        ))
        {
            _gates.Add(
                turns,
                new GateParts(
                    look,
                    _body,
                    look.MaterialOf(
                        PartColor.Housing,
                        kind,
                        lookNumber
                    )
                )
            );
        }

        Show(
            _alone,
            0f
        );
    }

    /// <summary>
    /// Returns the turn from the front to a side.
    /// </summary>
    /// <param name="turns">Quarter turns to the right.</param>
    private static Quaternion Turned(int turns)
    {
        return Quaternion.Euler(
            0f,
            90f * turns,
            0f
        );
    }

    /// <summary>
    /// The kind of piece.
    /// </summary>
    public BeltKind Kind { get; }

    /// <summary>
    /// False once the game has destroyed it.
    /// </summary>
    public bool Exists => _root != null;

    /// <summary>
    /// True while the game shows it. The game also keeps models it doesn't need now.
    /// </summary>
    public bool IsShown => _root.activeInHierarchy;

    /// <summary>
    /// The middle of the piece on the floor, in Unity's world.
    /// </summary>
    public Vector3 Position => _root.transform.position;

    /// <summary>
    /// Shows it as a piece without neighbours, such as one at the cursor of the build menu.
    /// </summary>
    public void ShowAlone()
    {
        Show(
            _alone,
            0f
        );
        foreach (GateParts gate in _gates.Values)
        {
            gate.Rest();
        }

        _live?.Rest();
    }

    /// <summary>
    /// Shows it as a piece in the town.
    /// </summary>
    /// <param name="shape">Its shape.</param>
    /// <param name="lift">How far to lift it above the floor, in cells.</param>
    public void ShowPlaced(
        PieceShape shape,
        float lift
    )
    {
        Show(
            shape,
            lift
        );
    }

    /// <summary>
    /// Moves its flaps and other parts with the items of the town.
    /// </summary>
    /// <param name="network">All pieces.</param>
    /// <param name="belt">The piece.</param>
    /// <param name="centre">The middle of the piece at its underside, in Unity's world.</param>
    /// <param name="items">The models of the items.</param>
    /// <param name="seconds">Seconds since the last time.</param>
    public void Move(
        BeltNetwork network,
        Belt belt,
        Vector3 centre,
        BeltRenderer items,
        float seconds
    )
    {
        _live?.Move(
            network,
            belt,
            centre,
            items,
            seconds
        );
        foreach ((int turns, GateParts gate) in _gates)
        {
            if (!gate.IsShown)
            {
                continue;
            }

            Direction outwards = belt.Facing.Turn(turns);
            Vector3 flaps = centre + (TownGrid.StepVector(outwards) * BeltSizes.FlapsAt(_shape[turns]));
            gate.Move(
                seconds,
                items.On(belt)
                    .Concat(items.On(network.At(belt.Cell.Step(outwards))))
                    .Select(item => item.ToThing(
                        flaps,
                        outwards
                    ))
                    .ToList()
            );
        }
    }

    /// <summary>
    /// Gives back what it has borrowed, once the game has destroyed it.
    /// </summary>
    public void Release()
    {
        foreach (GateParts gate in _gates.Values)
        {
            gate.Release();
        }
    }

    /// <summary>
    /// Changes the shape and height, unless it already has them.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <param name="lift">How far to lift it above the floor, in cells.</param>
    private void Show(
        PieceShape shape,
        float lift
    )
    {
        if (shape.Equals(_shape) && lift == _lift)
        {
            return;
        }

        _shape = shape;
        _lift = lift;
        _body.localPosition = Vector3.up * lift;
        _stand.sharedMesh = lift > 0f ? _look.MeshOf(
            ("Stand", shape, lift, PieceLooks.Middle(Kind)),
            () => PieceMeshes.Stand(
                shape,
                lift,
                PieceLooks.Middle(Kind)
            )
        ) : null;
        _belt.sharedMesh = _look.MeshOf(
            ("Belt", shape, PieceLooks.Middle(Kind)),
            () => PieceMeshes.Belt(
                shape,
                PieceLooks.Middle(Kind)
            )
        );
        _rails.sharedMesh = _look.MeshOf(
            ("Rails", shape, PieceLooks.Middle(Kind)),
            () => PieceMeshes.Rails(
                shape,
                PieceLooks.Middle(Kind)
            )
        );
        _live?.Fit(shape);
        foreach ((int turns, GateParts gate) in _gates)
        {
            if (!PieceShaper.HasGate(
                Kind,
                turns,
                shape[turns]
            ))
            {
                gate.Hide();
                continue;
            }

            Quaternion turn = Turned(turns);
            gate.Show(
                _look.MeshOf(
                    "Gate",
                    PieceMeshes.Gate
                ),
                turn * Vector3.forward * BeltSizes.GateAt(shape[turns]),
                turn
            );
        }
    }
}
