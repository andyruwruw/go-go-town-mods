using System;

namespace GoGoTownMods.SaveData.Core.Towns;

/// <summary>
/// Sends the host's town to one guest who is importing it, where <see cref="TownImport"/> receives it.
///
/// The town goes out in small blocks at a steady pace, so the game's own messages are not held up.
/// </summary>
internal sealed class TownFeed
{
    /// <summary>
    /// The size of a block in bytes. A multiple of 3, which base64 turns into text without padding.
    /// </summary>
    public const int BlockLength = 3000;

    /// <summary>
    /// The most blocks that may be on their way before the guest has confirmed one.
    /// </summary>
    public const int Window = 6;

    /// <summary>
    /// The time between two blocks, which makes about 73 KB a second.
    /// </summary>
    public const long MillisecondsBetweenBlocks = 40;

    /// <summary>
    /// Reads the town from disk.
    /// </summary>
    private readonly Func<byte[]> _read;

    /// <summary>
    /// The log for imports and problems.
    /// </summary>
    private readonly ISaveDataLog _log;

    /// <summary>
    /// The town being sent, or null when no import runs.
    /// </summary>
    private byte[] _town;

    /// <summary>
    /// The reason the guest can't have the town, while it still has to be sent.
    /// </summary>
    private TownProblem _problem;

    /// <summary>
    /// Number of blocks the guest has confirmed.
    /// </summary>
    private int _confirmed;

    /// <summary>
    /// Number of blocks that were sent, though some may have been lost.
    /// </summary>
    private int _sent;

    /// <summary>
    /// The earliest time for the next block.
    /// </summary>
    private long _nextBlock;

    /// <summary>
    /// Creates the feed for one guest.
    /// </summary>
    /// <param name="read">
    /// Reads the town as <see cref="TownPackage.ToBytes"/> writes it, or null when it was never saved.
    /// </param>
    /// <param name="log">The log for imports and problems.</param>
    public TownFeed(
        Func<byte[]> read,
        ISaveDataLog log
    )
    {
        _read = read;
        _log = log;
    }

    /// <summary>
    /// The guest's number for the import this feed last worked on, or 0.
    /// </summary>
    public int Import { get; private set; }

    /// <summary>
    /// Takes in a guest's message: a new import, a confirmation, or a repeat when something got lost.
    /// </summary>
    /// <param name="ask">The guest's message.</param>
    /// <param name="isAllowed">True when this guest may have the town, only checked at the start of an import.</param>
    public void Take(
        TownAsk ask,
        bool isAllowed
    )
    {
        if (ask.Import != Import || (_town == null && ask.Next == 0))
        {
            Begin(
                ask,
                isAllowed
            );
        }
        else if (_town != null && ask.Next == _confirmed)
        {
            _sent = _confirmed;
        }
        else if (_town != null && ask.Next > _confirmed && ask.Next <= Count)
        {
            _confirmed = ask.Next;
            _sent = Math.Max(
                _sent,
                _confirmed
            );
            if (_confirmed == Count)
            {
                _town = null;
                _log.Info("The guest has the whole town.");
            }
        }
    }

    /// <summary>
    /// Returns the message to send now, or null.
    /// </summary>
    /// <param name="now">A running clock in milliseconds.</param>
    public TownPart Next(long now)
    {
        if (_problem != TownProblem.None)
        {
            var refusal = new TownPart
            {
                Import = Import,
                Problem = _problem,
            };
            _problem = TownProblem.None;
            return refusal;
        }

        if (_town == null || _sent == Count || _sent - _confirmed >= Window || now < _nextBlock)
        {
            return null;
        }

        _nextBlock = now + MillisecondsBetweenBlocks;
        int start = _sent * BlockLength;
        return new TownPart
        {
            Import = Import,
            Number = _sent++,
            Count = Count,
            Data = _town.AsSpan(
                start,
                Math.Min(
                    BlockLength,
                    _town.Length - start
                )
            ).ToArray(),
        };
    }

    /// <summary>
    /// Number of blocks the whole town has.
    /// </summary>
    private int Count => (_town.Length + BlockLength - 1) / BlockLength;

    /// <summary>
    /// Reads the town, or notes why the guest can't have it.
    /// </summary>
    /// <param name="ask">The first message of an import.</param>
    /// <param name="isAllowed">True when this guest may have the town.</param>
    private void Begin(
        TownAsk ask,
        bool isAllowed
    )
    {
        Import = ask.Import;
        _town = null;
        _confirmed = 0;
        _sent = 0;
        _problem = isAllowed ? Read(ask) : TownProblem.NotAllowed;
        if (_problem == TownProblem.None)
        {
            _log.Info($"A guest imports this town ({_town.Length / 1024} KB).");
        }
        else
        {
            _log.Info($"A guest wanted to import this town and could not: {_problem}.");
        }
    }

    /// <summary>
    /// Reads the town from disk once, so all blocks match even if the game saves again meanwhile.
    /// </summary>
    /// <param name="ask">The first message of an import.</param>
    private TownProblem Read(TownAsk ask)
    {
        if (ask.Next != 0)
        {
            return TownProblem.Failed;
        }

        try
        {
            _town = _read();
            return _town == null ? TownProblem.NotSaved : TownProblem.None;
        }
        catch (Exception ex)
        {
            _log.Warning($"Could not read this town for a guest: {ExceptionText.Of(ex)}");
            return TownProblem.Failed;
        }
    }
}
