using System;
using System.Collections.Generic;

namespace GoGoTownMods.ConveyorBelts.Core.Coop;

/// <summary>
/// Shows a guest what the host's <see cref="BeltRecorder"/> has written down.
///
/// It stays a moment behind, so that the next message is there before it is needed. When the messages come late or
/// early, it plays a little slower or faster instead of stopping or jumping.
/// </summary>
internal sealed class BeltPlayback
{
    /// <summary>
    /// How far it stays behind the host, in seconds.
    /// </summary>
    private const float DelaySeconds = 0.2f;

    /// <summary>
    /// How far behind it may get before it skips ahead, in seconds.
    /// </summary>
    private const float MaxDelaySeconds = 1.5f;

    /// <summary>
    /// How strongly it speeds up or slows down. At 1, it would stop when no time is left.
    /// </summary>
    private const float Correction = 0.5f;

    /// <summary>
    /// The belts it shows.
    /// </summary>
    private readonly BeltCopy _copy;

    /// <summary>
    /// The changes that are still to come.
    /// </summary>
    private readonly Queue<BeltStep> _steps = new();

    /// <summary>
    /// The moment it shows, like <see cref="BeltStep.At"/>.
    /// </summary>
    private double _now;

    /// <summary>
    /// The moment up to which the host has told everything.
    /// </summary>
    private double _end;

    /// <summary>
    /// True once the host has told how everything started.
    /// </summary>
    private bool _hasStarted;

    /// <summary>
    /// Creates it with nothing to show.
    /// </summary>
    /// <param name="copy">The belts to show it on.</param>
    public BeltPlayback(BeltCopy copy)
    {
        _copy = copy;
    }

    /// <summary>
    /// Takes in a message from the host.
    /// </summary>
    /// <param name="batch">The message.</param>
    public void Add(BeltBatch batch)
    {
        if (batch.IsStart)
        {
            Clear();
            _hasStarted = true;
            _now = batch.From;
        }

        if (_hasStarted)
        {
            batch.Steps.ForEach(_steps.Enqueue);
            _end = batch.To;
        }
    }

    /// <summary>
    /// Plays on, and returns how many cells an item at normal speed has moved.
    /// </summary>
    /// <param name="seconds">Time since the last call.</param>
    /// <param name="cellsPerSecond">How many cells an item at normal speed moves on the host in a second.</param>
    public float Play(
        float seconds,
        float cellsPerSecond
    )
    {
        double left = _end - _now;
        double usual = DelaySeconds * cellsPerSecond;
        double cells = left > MaxDelaySeconds * cellsPerSecond
            ? left - usual
            : seconds * cellsPerSecond * (1d + (Correction * ((left / usual) - 1d)));
        return PlayTo(Math.Min(
            _end,
            _now + cells
        ));
    }

    /// <summary>
    /// Skips to the newest moment.
    /// </summary>
    public void Skip()
    {
        PlayTo(_end);
    }

    /// <summary>
    /// Forgets everything, until the host tells how things are.
    /// </summary>
    public void Clear()
    {
        _copy.Clear();
        _steps.Clear();
        _hasStarted = false;
        _now = 0d;
        _end = 0d;
    }

    /// <summary>
    /// Moves everything on to a moment, and returns how many cells that is.
    /// </summary>
    /// <param name="moment">The moment, like <see cref="BeltStep.At"/>.</param>
    private float PlayTo(double moment)
    {
        double start = _now;
        while (_steps.TryPeek(out BeltStep step) && step.At <= moment)
        {
            _steps.Dequeue();
            _copy.Advance((float)(step.At - _now));
            _now = step.At;
            step.Changes.ForEach(_copy.Apply);
        }

        _copy.Advance((float)(moment - _now));
        _now = moment;
        return (float)(_now - start);
    }
}
