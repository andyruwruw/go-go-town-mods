using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// The ring and the disc on a teleporter, and the light they cast. They are dark while it has no other end, and flash
/// when an item appears or vanishes.
/// </summary>
public sealed class PadLight : LivePart
{
    /// <summary>
    /// Height of the light, in cells.
    /// </summary>
    private const float Height = 0.5f;

    /// <summary>
    /// How far the light reaches, in cells.
    /// </summary>
    private const float Range = 1.6f;

    /// <summary>
    /// How bright the light is.
    /// </summary>
    private const float Strength = 0.4f;

    /// <summary>
    /// How far the light reaches at the start of a flash, in cells.
    /// </summary>
    private const float FlashRange = 2.4f;

    /// <summary>
    /// How bright the light is at the start of a flash.
    /// </summary>
    private const float FlashStrength = 3f;

    /// <summary>
    /// How much white is in the light at the start of a flash.
    /// </summary>
    private const float FlashWhite = 0.7f;

    /// <summary>
    /// The mesh of the ring and the disc.
    /// </summary>
    private readonly Mesh _mesh;

    /// <summary>
    /// Shows them while they are dark.
    /// </summary>
    private readonly MeshFilter _dark;

    /// <summary>
    /// Shows them while they are lit.
    /// </summary>
    private readonly MeshFilter _lit;

    /// <summary>
    /// Shows them at the start of a flash.
    /// </summary>
    private readonly MeshFilter _white;

    /// <summary>
    /// The light around the teleporter.
    /// </summary>
    private readonly Light _light;

    /// <summary>
    /// The colour of the light between flashes.
    /// </summary>
    private readonly Color _color;

    /// <summary>
    /// The flash.
    /// </summary>
    private readonly PadFlash _flash = new();

    /// <summary>
    /// The one of the three that has the mesh now.
    /// </summary>
    private MeshFilter _shown;

    /// <summary>
    /// How bright the flash is that the light shows now, from 0 to 1.
    /// </summary>
    private float _flashShown;

    /// <summary>
    /// Creates the parts, lit.
    /// </summary>
    /// <param name="look">The meshes and materials.</param>
    /// <param name="parent">The object to put them in.</param>
    /// <param name="lookNumber">The number of the teleporter's look.</param>
    public PadLight(
        BeltLook look,
        Transform parent,
        int lookNumber
    )
    {
        _mesh = look.MeshOf(
            "Teleporter pad",
            PieceParts.Pad
        );
        _dark = AddPad(
            look,
            parent,
            PartColor.Frame,
            lookNumber
        );
        _lit = AddPad(
            look,
            parent,
            PartColor.Glow,
            lookNumber
        );
        _white = AddPad(
            look,
            parent,
            PartColor.Flash,
            lookNumber
        );
        _color = PieceColors.GlowOf(
            BeltKind.Teleporter,
            lookNumber,
            0f
        );
        _light = AddLight(parent);
        Shine(0f);
        Rest();
    }

    /// <summary>
    /// Adds the ring and the disc in one colour, without a mesh.
    /// </summary>
    /// <param name="look">The meshes and materials.</param>
    /// <param name="parent">The object to put them in.</param>
    /// <param name="color">The colour.</param>
    /// <param name="lookNumber">The number of the teleporter's look.</param>
    private static MeshFilter AddPad(
        BeltLook look,
        Transform parent,
        PartColor color,
        int lookNumber
    )
    {
        return BeltLook.AddPart(
            parent,
            $"Pad {color}",
            look.MaterialOf(
                color,
                BeltKind.Teleporter,
                lookNumber
            )
        );
    }

    /// <summary>
    /// Adds the light around the teleporter.
    /// </summary>
    /// <param name="parent">The object to put it in.</param>
    private static Light AddLight(Transform parent)
    {
        var lamp = new GameObject("Light");
        lamp.transform.SetParent(
            parent,
            false
        );
        lamp.transform.localPosition = Vector3.up * Height;
        Light light = lamp.AddComponent<Light>();
        light.type = LightType.Point;
        light.shadows = LightShadows.None;
        return light;
    }

    /// <summary>
    /// Lights up while the teleporter has another end, and flashes with its items.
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
        _flash.Move(
            belt.Teleports,
            seconds
        );
        Show(belt.Partner != null);
    }

    /// <summary>
    /// Lights up without a flash, as in the build menu.
    /// </summary>
    public override void Rest()
    {
        _flash.Rest();
        Show(true);
    }

    /// <summary>
    /// Shows the pad and the light as they are now.
    /// </summary>
    /// <param name="isLit">Whether the teleporter has another end.</param>
    private void Show(bool isLit)
    {
        MeshFilter pad = !isLit ? _dark : _flash.IsWhite ? _white : _lit;
        if (pad != _shown)
        {
            if (_shown != null)
            {
                _shown.sharedMesh = null;
            }

            pad.sharedMesh = _mesh;
            _shown = pad;
            _light.enabled = isLit;
        }

        if (_flash.Strength != _flashShown)
        {
            Shine(_flash.Strength);
        }
    }

    /// <summary>
    /// Sets how bright the light is.
    /// </summary>
    /// <param name="flash">How bright the flash is, from 0 to 1.</param>
    private void Shine(float flash)
    {
        _flashShown = flash;
        _light.range = Mathf.Lerp(
            Range,
            FlashRange,
            flash
        );
        _light.intensity = Mathf.Lerp(
            Strength,
            FlashStrength,
            flash
        );
        _light.color = Color.Lerp(
            _color,
            Color.white,
            FlashWhite * flash
        );
    }
}
