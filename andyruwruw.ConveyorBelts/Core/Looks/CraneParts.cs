using System.Collections.Generic;
using System.Numerics;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Models the little crane of a splitter, see <see cref="ClawArm"/>, and the stopper that holds the stack back.
/// </summary>
public static class CraneParts
{
    /// <summary>
    /// Number of fingers of the claw.
    /// </summary>
    public const int Fingers = 3;

    /// <summary>
    /// Height of the top of the stopper.
    /// </summary>
    public const float StopperTop = 0.33f;

    /// <summary>
    /// Height of the fixed part of the mast. The other part comes out of it.
    /// </summary>
    private const float MastHeight = 0.62f;

    /// <summary>
    /// How far the arm reaches from the mast.
    /// </summary>
    private const float ArmLength = 0.67f;

    /// <summary>
    /// How far the weight on the other end of the arm is from the mast.
    /// </summary>
    private const float WeightAt = 0.13f;

    /// <summary>
    /// Returns the parts that never move: the lower part of the mast.
    /// </summary>
    public static IEnumerable<PiecePart> Mast()
    {
        var foot = new Vector3(
            ClawArm.MastAt,
            0f,
            ClawArm.MastAt
        );
        return new[]
        {
            new PiecePart
            {
                Color = PartColor.Housing,
                Model = new MeshData().Moved(foot).Lathe(
                    (0.075f, 0f),
                    (0.075f, 0.05f),
                    (0.055f, 0.08f),
                    (0.055f, MastHeight)
                ),
            },
            new PiecePart
            {
                Color = PartColor.Frame,
                Model = new MeshData().Moved(foot).Lathe(
                    (0.055f, MastHeight - 0.065f),
                    (0.068f, MastHeight - 0.055f),
                    (0.068f, MastHeight),
                    (0.056f, MastHeight + 0.012f),
                    (0f, MastHeight + 0.012f)
                ),
            },
        };
    }

    /// <summary>
    /// Models the low wall at the front that the stack stands behind. The claw lifts items over it.
    /// </summary>
    public static MeshData Stopper()
    {
        const float Near = 0.375f;
        const float Far = 0.44f;
        const float HalfWidth = 0.375f;
        MeshData mesh = new MeshData().Box(
            new Vector3(
                -HalfWidth,
                BeltSizes.Surface + 0.015f,
                Near
            ),
            new Vector3(
                HalfWidth,
                StopperTop,
                Far
            ),
            0.016f
        );
        foreach (float hand in new[] { -1f, 1f })
        {
            const float Middle = 0.36f;
            const float Half = 0.015f;
            mesh.Box(
                new Vector3(
                    (hand * Middle) - Half,
                    0f,
                    Near + 0.005f
                ),
                new Vector3(
                    (hand * Middle) + Half,
                    BeltSizes.Surface + 0.03f,
                    Far - 0.005f
                ),
                0.003f
            );
        }

        return mesh;
    }

    /// <summary>
    /// Models the upper part of the mast, one cell high. It gets stretched to the height of the arm.
    /// </summary>
    public static MeshData Pole()
    {
        return Thin(
            (0.038f, 0f),
            (0.038f, 1f)
        );
    }

    /// <summary>
    /// Returns the parts of the arm. The origin is in the mast at the underside of the arm, which points forward.
    /// </summary>
    public static IEnumerable<PiecePart> Arm()
    {
        const float Half = 0.036f;
        return new[]
        {
            new PiecePart
            {
                Color = PartColor.Housing,
                Model = new MeshData().Slab(
                    -Half,
                    Half,
                    new Vector2(
                        -WeightAt,
                        0f
                    ),
                    new Vector2(
                        ArmLength,
                        0f
                    ),
                    new Vector2(
                        ArmLength,
                        0.045f
                    ),
                    new Vector2(
                        0.05f,
                        0.1f
                    ),
                    new Vector2(
                        -0.05f,
                        0.1f
                    ),
                    new Vector2(
                        -WeightAt,
                        0.05f
                    )
                ).Lathe(
                    (0.062f, -0.02f),
                    (0.062f, 0.115f),
                    (0.05f, 0.13f),
                    (0f, 0.13f)
                ),
            },
            new PiecePart
            {
                Color = PartColor.Frame,
                Model = new MeshData().Box(
                    new Vector3(
                        -0.06f,
                        -0.05f,
                        -WeightAt - 0.035f
                    ),
                    new Vector3(
                        0.06f,
                        0.08f,
                        -WeightAt + 0.045f
                    ),
                    0.016f
                ),
            },
        };
    }

    /// <summary>
    /// Models the trolley that runs along the arm. The origin is at the underside of the arm.
    /// </summary>
    public static MeshData Trolley()
    {
        return new MeshData().Box(
            new Vector3(
                -0.052f,
                -0.035f,
                -0.052f
            ),
            new Vector3(
                0.052f,
                0.03f,
                0.052f
            ),
            0.01f
        );
    }

    /// <summary>
    /// Models the rope, one cell long. It hangs down from its origin and gets stretched to the length it needs.
    /// </summary>
    public static MeshData Rope()
    {
        return Thin(
            (0.014f, -1f),
            (0.014f, 0f)
        );
    }

    /// <summary>
    /// Models the middle of the claw. The origin is at the height of the joints.
    /// </summary>
    public static MeshData Hub()
    {
        return Thin(
            (0f, -0.035f),
            (0.045f, -0.027f),
            (0.072f, 0f),
            (0.064f, 0.035f),
            (0.028f, 0.058f),
            (0.028f, 0.08f),
            (0f, 0.08f)
        );
    }

    /// <summary>
    /// Models a finger that hangs straight down from its joint, with the outside to the front.
    /// </summary>
    public static MeshData Finger()
    {
        const float Half = 0.029f;
        var elbow = new Vector2(
            0.06f,
            -0.085f
        );
        return new MeshData().Slab(
            -Half,
            Half,
            new Vector2(
                -0.015f,
                0.01f
            ),
            new Vector2(
                0.015f,
                0.02f
            ),
            elbow + new Vector2(
                0.018f,
                0f
            ),
            elbow - new Vector2(
                0.018f,
                0f
            )
        ).Slab(
            -Half * 0.8f,
            Half * 0.8f,
            elbow - new Vector2(
                0.018f,
                0f
            ),
            elbow + new Vector2(
                0.018f,
                0f
            ),
            new Vector2(
                0.01f,
                -ClawArm.Finger
            ),
            new Vector2(
                0f,
                -ClawArm.Finger
            )
        );
    }

    /// <summary>
    /// Models a round body that is too thin to need many faces.
    /// </summary>
    /// <param name="outline">Its outline, like for <see cref="MeshData.Lathe"/>.</param>
    private static MeshData Thin(params (float Radius, float Height)[] outline)
    {
        return new MeshData().Around(
            12,
            _ => outline
        );
    }
}
