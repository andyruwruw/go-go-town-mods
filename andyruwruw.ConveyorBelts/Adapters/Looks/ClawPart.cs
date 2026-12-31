using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// The little crane of a splitter, whose claw takes items off the stack and sets them down on the next piece.
/// </summary>
public sealed class ClawPart : LivePart
{
    /// <summary>
    /// How the claw and the arm move.
    /// </summary>
    private readonly ClawArm _arm = new();

    /// <summary>
    /// The meshes and materials.
    /// </summary>
    private readonly BeltLook _look;

    /// <summary>
    /// The low wall that holds the stack back.
    /// </summary>
    private readonly MeshFilter _stopper;

    /// <summary>
    /// The upper part of the mast.
    /// </summary>
    private readonly Transform _pole;

    /// <summary>
    /// The arm on top of the mast.
    /// </summary>
    private readonly Transform _beam;

    /// <summary>
    /// The trolley that runs along the arm.
    /// </summary>
    private readonly Transform _trolley;

    /// <summary>
    /// The rope from the trolley to the claw.
    /// </summary>
    private readonly Transform _rope;

    /// <summary>
    /// The claw.
    /// </summary>
    private readonly Transform _claw;

    /// <summary>
    /// The fingers of the claw.
    /// </summary>
    private readonly List<Transform> _fingers;

    /// <summary>
    /// The place, height, and opening of the claw and the height of the arm that the parts show now.
    /// </summary>
    private (float Along, float Height, float Opening, float ArmHeight) _shown;

    /// <summary>
    /// Creates it at rest.
    /// </summary>
    /// <param name="look">The meshes and materials.</param>
    /// <param name="parent">The object to put it in.</param>
    public ClawPart(
        BeltLook look,
        Transform parent
    )
    {
        _look = look;
        _stopper = BeltLook.AddPart(
            parent,
            "Stopper",
            look.MaterialOf(
                PartColor.Housing,
                BeltKind.Splitter,
                0
            )
        );
        _pole = Add(
            parent,
            "Pole",
            PartColor.Plate,
            CraneParts.Pole
        );
        _beam = new GameObject("Arm").transform;
        _beam.SetParent(
            parent,
            false
        );
        look.AddParts(
            _beam,
            "Arm",
            CraneParts.Arm(),
            BeltKind.Splitter,
            0
        );
        _trolley = Add(
            _beam,
            "Trolley",
            PartColor.Frame,
            CraneParts.Trolley
        );
        _rope = Add(
            _beam,
            "Rope",
            PartColor.Frame,
            CraneParts.Rope
        );
        _claw = Add(
            parent,
            "Claw",
            PartColor.Plate,
            CraneParts.Hub
        );
        _fingers = Enumerable.Range(
            0,
            CraneParts.Fingers
        ).Select(_ => Add(
            _claw,
            "Finger",
            PartColor.Plate,
            CraneParts.Finger
        )).ToList();
        Show();
    }

    /// <summary>
    /// Shows the stopper, unless a gate is in its place.
    /// </summary>
    /// <param name="shape">The shape of the piece.</param>
    public override void Fit(PieceShape shape)
    {
        _stopper.sharedMesh = PieceShaper.HasStopper(
            BeltKind.Splitter,
            0,
            shape[0]
        ) ? _look.MeshOf(
            "Stopper",
            CraneParts.Stopper
        ) : null;
    }

    /// <summary>
    /// Moves the claw with the items that leave the splitter.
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
        BeltItem leaving = network.LeavingFrom(belt);
        _arm.Move(
            items.VisualOf(leaving)?.ToLoad(
                centre,
                belt.Facing
            ),
            ClawArm.HoldOn(
                leaving,
                network.At(belt.Cell.Step(belt.Facing))?.Kind
            ),
            (items.VisualOf(belt.OnTop) ?? items.VisualOf(belt.Item))?.ToLoad(
                centre,
                belt.Facing
            ),
            seconds
        );
        Show();
    }

    /// <summary>
    /// Puts the crane to rest at once.
    /// </summary>
    public override void Rest()
    {
        _arm.Rest();
        Show();
    }

    /// <summary>
    /// Adds a part of the crane and returns its object.
    /// </summary>
    /// <param name="parent">The object to put it in.</param>
    /// <param name="name">Its name, also for the mesh.</param>
    /// <param name="color">Its colour.</param>
    /// <param name="model">Models it.</param>
    private Transform Add(
        Transform parent,
        string name,
        PartColor color,
        System.Func<MeshData> model
    )
    {
        MeshFilter part = BeltLook.AddPart(
            parent,
            name,
            _look.MaterialOf(
                color,
                BeltKind.Splitter,
                0
            )
        );
        part.sharedMesh = _look.MeshOf(
            $"Crane {name}",
            model
        );
        return part.transform;
    }

    /// <summary>
    /// Moves the parts to where the crane has them, unless they are there already.
    /// </summary>
    private void Show()
    {
        ClawPose claw = _arm.Claw;
        (float Along, float Height, float Opening, float ArmHeight) now = (claw.Along, claw.Height, claw.Opening, _arm.ArmHeight);
        if (now == _shown)
        {
            return;
        }

        _shown = now;
        _pole.localPosition = new Vector3(
            ClawArm.MastAt,
            0f,
            ClawArm.MastAt
        );
        _pole.localScale = new Vector3(
            1f,
            _arm.ArmHeight,
            1f
        );
        _beam.localPosition = new Vector3(
            ClawArm.MastAt,
            _arm.ArmHeight,
            ClawArm.MastAt
        );
        _beam.localRotation = Quaternion.Euler(
            0f,
            _arm.ArmDegrees,
            0f
        );
        _trolley.localPosition = Vector3.forward * _arm.ArmReach;
        _rope.localPosition = _trolley.localPosition;
        _rope.localScale = new Vector3(
            1f,
            _arm.ArmHeight - claw.Height,
            1f
        );
        _claw.localPosition = new Vector3(
            0f,
            claw.Height,
            claw.Along
        );
        for (int i = 0; i < _fingers.Count; i++)
        {
            Quaternion turn = Quaternion.Euler(
                0f,
                180f + (360f * i / _fingers.Count),
                0f
            );
            _fingers[i].localPosition = turn * Vector3.forward * ClawArm.JointAt;
            _fingers[i].localRotation = turn * Quaternion.Euler(
                -_arm.FingerDegrees,
                0f,
                0f
            );
        }
    }
}
