using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace GoGoTownMods.ConveyorBelts.Core.Coop;

/// <summary>
/// Reads a <see cref="BeltBatch"/> that a <see cref="BatchWriter"/> has written, in the same order.
/// </summary>
internal sealed class BatchReader
{
    /// <summary>
    /// Reads the bytes.
    /// </summary>
    private readonly BinaryReader _reader;

    /// <summary>
    /// The names that were spelled out so far, by their number.
    /// </summary>
    private readonly List<string> _names = new();

    /// <summary>
    /// Creates a reader for one message.
    /// </summary>
    /// <param name="reader">Reads the bytes.</param>
    public BatchReader(BinaryReader reader)
    {
        _reader = reader;
    }

    /// <summary>
    /// Reads the message. Throws when it is damaged.
    /// </summary>
    public BeltBatch Read()
    {
        bool isStart = _reader.ReadBoolean();
        double from = _reader.ReadDouble();
        double to = from + _reader.ReadSingle();
        var steps = new List<BeltStep>();
        for (int left = _reader.Read7BitEncodedInt(); left > 0; left--)
        {
            var step = new BeltStep { At = from + _reader.ReadSingle() };
            for (int changes = _reader.Read7BitEncodedInt(); changes > 0; changes--)
            {
                step.Changes.Add(ReadChange());
            }

            steps.Add(step);
        }

        return new BeltBatch
        {
            IsStart = isStart,
            From = from,
            To = to,
            Steps = steps,
        };
    }

    /// <summary>
    /// Reads a change.
    /// </summary>
    private PieceChange ReadChange()
    {
        int id = _reader.Read7BitEncodedInt();
        var flags = (ChangeFlags)_reader.ReadByte();
        return new PieceChange
        {
            Id = id,
            IsGone = flags.HasFlag(ChangeFlags.Gone),
            Place = flags.HasFlag(ChangeFlags.Place) ? ReadPlace() : null,
            Load = flags.HasFlag(ChangeFlags.Load) ? ReadLoad(flags) : null,
        };
    }

    /// <summary>
    /// Reads a place with the settings.
    /// </summary>
    private PiecePlace ReadPlace()
    {
        var kind = (BeltKind)_reader.ReadByte();
        if (!Enum.IsDefined(kind))
        {
            throw new InvalidDataException($"There is no piece of kind {kind}.");
        }

        var cell = new Cell(
            _reader.Read7BitEncodedInt(),
            _reader.Read7BitEncodedInt(),
            _reader.Read7BitEncodedInt()
        );
        Direction facing = ReadDirection();
        int look = _reader.Read7BitEncodedInt();
        int amount = _reader.Read7BitEncodedInt();
        var items = new Dictionary<Side, string>();
        for (int left = _reader.Read7BitEncodedInt(); left > 0; left--)
        {
            var side = (Side)_reader.ReadByte();
            items[side] = ReadName();
        }

        return new PiecePlace
        {
            Kind = kind,
            Cell = cell,
            Facing = facing,
            Setup = new PieceSetup
            {
                Look = look,
                Amount = amount,
                Items = items,
            },
        };
    }

    /// <summary>
    /// Reads the items of a piece.
    /// </summary>
    /// <param name="flags">The items there are.</param>
    private PieceLoad ReadLoad(ChangeFlags flags)
    {
        return new PieceLoad
        {
            LastFedFrom = ReadDirection(),
            Teleports = _reader.Read7BitEncodedInt(),
            Partner = flags.HasFlag(ChangeFlags.Partner) ? _reader.Read7BitEncodedInt() : null,
            Item = flags.HasFlag(ChangeFlags.Item) ? ReadItem() : null,
            Joining = flags.HasFlag(ChangeFlags.Joining) ? ReadItem() : null,
            Leaving = flags.HasFlag(ChangeFlags.Leaving) ? ReadItem() : null,
            OnTop = flags.HasFlag(ChangeFlags.OnTop) ? ReadItem() : null,
        };
    }

    /// <summary>
    /// Reads an item.
    /// </summary>
    private ItemState ReadItem()
    {
        var flags = (ItemFlags)_reader.ReadByte();
        bool isUndelivered = flags.HasFlag(ItemFlags.Undelivered);
        return new ItemState
        {
            Heading = (Direction)(flags & ItemFlags.Heading),
            Teleported = flags.HasFlag(ItemFlags.Teleported),
            IsUndelivered = isUndelivered,
            IsDelivered = flags.HasFlag(ItemFlags.Delivered),
            IsInBuilding = flags.HasFlag(ItemFlags.InBuilding),
            Id = _reader.Read7BitEncodedInt(),
            Name = ReadName(),
            Count = _reader.Read7BitEncodedInt(),
            Travel = _reader.ReadSingle(),
            Wall = isUndelivered ? _reader.ReadSingle() : 0f,
            Origin = flags.HasFlag(ItemFlags.Origin) ? new Vector3(
                _reader.ReadSingle(),
                _reader.ReadSingle(),
                _reader.ReadSingle()
            ) : null,
            Below = flags.HasFlag(ItemFlags.Below) ? _reader.Read7BitEncodedInt() : 0,
        };
    }

    /// <summary>
    /// Reads a direction.
    /// </summary>
    private Direction ReadDirection()
    {
        return (Direction)(_reader.ReadByte() % DirectionMath.Count);
    }

    /// <summary>
    /// Reads a name, which is only spelled out the first time.
    /// </summary>
    private string ReadName()
    {
        int number = _reader.Read7BitEncodedInt();
        if (number == _names.Count)
        {
            _names.Add(_reader.ReadString());
        }

        return number >= 0 && number < _names.Count ? _names[number] : throw new InvalidDataException("A name is missing.");
    }
}
