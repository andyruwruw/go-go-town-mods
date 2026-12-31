using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The flash of a teleporter when an item appears on it or vanishes. While one lasts there is no other, so fast belts
/// don't make it flicker.
/// </summary>
public sealed class PadFlash
{
    /// <summary>
    /// How long a flash lasts, in seconds.
    /// </summary>
    public const float Seconds = 0.45f;

    /// <summary>
    /// How long the pad itself is white, in seconds.
    /// </summary>
    private const float WhiteSeconds = 0.12f;

    /// <summary>
    /// The <see cref="Belt.Teleports"/> it has seen, or null before the first time.
    /// </summary>
    private int? _seen;

    /// <summary>
    /// How much longer the flash lasts, in seconds.
    /// </summary>
    private float _left;

    /// <summary>
    /// How bright the flash is, from 0 to 1. It starts at once and fades quickly at first.
    /// </summary>
    public float Strength => _left / Seconds * (_left / Seconds);

    /// <summary>
    /// True at the start of a flash, while the pad itself is white.
    /// </summary>
    public bool IsWhite => _left > Seconds - WhiteSeconds;

    /// <summary>
    /// Lets the flash fade, and starts one when an item has come or gone.
    /// </summary>
    /// <param name="teleports">The <see cref="Belt.Teleports"/> now.</param>
    /// <param name="seconds">Seconds since the last time.</param>
    public void Move(
        int teleports,
        float seconds
    )
    {
        _left = Math.Max(
            0f,
            _left - seconds
        );
        if (_left == 0f && _seen != null && _seen != teleports)
        {
            _left = Seconds;
        }

        _seen = teleports;
    }

    /// <summary>
    /// Ends the flash at once.
    /// </summary>
    public void Rest()
    {
        _seen = null;
        _left = 0f;
    }
}
