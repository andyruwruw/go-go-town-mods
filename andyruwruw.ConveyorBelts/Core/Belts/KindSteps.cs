using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// How far the items on each kind of piece move in one step.
/// </summary>
internal sealed class KindSteps
{
    /// <summary>
    /// Every kind of piece.
    /// </summary>
    private static readonly BeltKind[] Kinds = Enum.GetValues<BeltKind>();

    /// <summary>
    /// Returns the speed of a kind of piece, as a factor.
    /// </summary>
    private readonly Func<BeltKind, float> _speed;

    /// <summary>
    /// The number of cells by <see cref="BeltKind"/>.
    /// </summary>
    private readonly float[] _cells = new float[Kinds.Length];

    /// <summary>
    /// Creates it without a step.
    /// </summary>
    /// <param name="speed">
    /// Returns the speed of a kind of piece, as a factor. Null for the same speed everywhere.
    /// </param>
    public KindSteps(Func<BeltKind, float> speed)
    {
        _speed = speed ?? (_ => 1f);
    }

    /// <summary>
    /// Returns how many cells the items on a piece move in this step.
    /// </summary>
    /// <param name="belt">The piece.</param>
    public float On(Belt belt)
    {
        return _cells[(int)belt.Kind];
    }

    /// <summary>
    /// Starts a step.
    /// </summary>
    /// <param name="cells">How many cells a piece at normal speed moves its item.</param>
    public void Start(float cells)
    {
        foreach (BeltKind kind in Kinds)
        {
            _cells[(int)kind] = cells * _speed(kind);
        }
    }
}
