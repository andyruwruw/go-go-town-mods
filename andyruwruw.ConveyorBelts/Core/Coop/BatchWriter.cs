using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace GoGoTownMods.ConveyorBelts.Core.Coop;

/// <summary>
/// Writes a <see cref="BeltBatch"/> in few bytes. <see cref="BatchReader"/> reads it in the same order.
/// </summary>
internal sealed class BatchWriter
{
    /// <summary>
    /// Writes the bytes.
    /// </summary>
    private readonly BinaryWriter _writer;

    /// <summary>
    /// The numbers of the names that were already written. Each name is only spelled out the first time.
    /// </summary>
    private readonly Dictionary<string, int> _names = new();

    /// <summary>
    /// Creates a writer for one message.
    /// </summary>
    /// <param name="writer">Writes the bytes.</param>
    public BatchWriter(BinaryWriter writer)
    {
        _writer = writer;
    }

    /// <summary>
    /// Returns which parts an item has.
    /// </summary>
    /// <param name="item">The item.</param>
    private static ItemFlags FlagsOf(ItemState item)
    {
        return (ItemFlags)item.Heading
            | (item.Teleported ? ItemFlags.Teleported : 0)
            | (item.IsUndelivered ? ItemFlags.Undelivered : 0)
            | (item.IsDelivered ? ItemFlags.Delivered : 0)
            | (item.IsInBuilding ? ItemFlags.InBuilding : 0)
            | (item.Origin != null ? ItemFlags.Origin : 0)
            | (item.Below != 0 ? ItemFlags.Below : 0);
    }

    /// <summary>
    /// Returns which parts a change has.
    /// </summary>
    /// <param name="change">The change.</param>
    private static ChangeFlags FlagsOf(PieceChange change)
    {
        PieceLoad load = change.Load;
        return (change.IsGone ? ChangeFlags.Gone : ChangeFlags.None)
            | (change.Place != null ? ChangeFlags.Place : ChangeFlags.None)
            | (load != null ? ChangeFlags.Load : ChangeFlags.None)
            | (load?.Item != null ? ChangeFlags.Item : ChangeFlags.None)
            | (load?.Joining != null ? ChangeFlags.Joining : ChangeFlags.None)
            | (load?.Leaving != null ? ChangeFlags.Leaving : ChangeFlags.None)
            | (load?.OnTop != null ? ChangeFlags.OnTop : ChangeFlags.None)
            | (load?.Partner != null ? ChangeFlags.Partner : ChangeFlags.None);
    }

    /// <summary>
    /// Writes the message.
    /// </summary>
    /// <param name="batch">The message.</param>
    public void Write(BeltBatch batch)
    {
        _writer.Write(batch.IsStart);
        _writer.Write(batch.From);
        _writer.Write((float)(batch.To - batch.From));
        _writer.Write7BitEncodedInt(batch.Steps.Count);
        foreach (BeltStep step in batch.Steps)
        {
            _writer.Write((float)(step.At - batch.From));
            _writer.Write7BitEncodedInt(step.Changes.Count);
            step.Changes.ForEach(Write);
        }
    }

    /// <summary>
    /// Writes a change.
    /// </summary>
    /// <param name="change">The change.</param>
    private void Write(PieceChange change)
    {
        _writer.Write7BitEncodedInt(change.Id);
        _writer.Write((byte)FlagsOf(change));
        if (change.Place != null)
        {
            Write(change.Place);
        }

        if (change.Load != null)
        {
            Write(change.Load);
        }
    }

    /// <summary>
    /// Writes a place with the settings.
    /// </summary>
    /// <param name="place">The place.</param>
    private void Write(PiecePlace place)
    {
        _writer.Write((byte)place.Kind);
        _writer.Write7BitEncodedInt(place.Cell.Level);
        _writer.Write7BitEncodedInt(place.Cell.X);
        _writer.Write7BitEncodedInt(place.Cell.Y);
        _writer.Write((byte)place.Facing);
        _writer.Write7BitEncodedInt(place.Setup.Look);
        _writer.Write7BitEncodedInt(place.Setup.Amount);
        _writer.Write7BitEncodedInt(place.Setup.Items.Count);
        foreach (KeyValuePair<Side, string> item in place.Setup.Items)
        {
            _writer.Write((byte)item.Key);
            Write(item.Value);
        }
    }

    /// <summary>
    /// Writes the items of a piece.
    /// </summary>
    /// <param name="load">The items.</param>
    private void Write(PieceLoad load)
    {
        _writer.Write((byte)load.LastFedFrom);
        _writer.Write7BitEncodedInt(load.Teleports);
        if (load.Partner is int partner)
        {
            _writer.Write7BitEncodedInt(partner);
        }

        foreach (ItemState item in new[] { load.Item, load.Joining, load.Leaving, load.OnTop })
        {
            if (item != null)
            {
                Write(item);
            }
        }
    }

    /// <summary>
    /// Writes an item.
    /// </summary>
    /// <param name="item">The item.</param>
    private void Write(ItemState item)
    {
        _writer.Write((byte)FlagsOf(item));
        _writer.Write7BitEncodedInt(item.Id);
        Write(item.Name);
        _writer.Write7BitEncodedInt(item.Count);
        _writer.Write(item.Travel);
        if (item.IsUndelivered)
        {
            _writer.Write(item.Wall);
        }

        if (item.Origin is Vector3 origin)
        {
            _writer.Write(origin.X);
            _writer.Write(origin.Y);
            _writer.Write(origin.Z);
        }

        if (item.Below != 0)
        {
            _writer.Write7BitEncodedInt(item.Below);
        }
    }

    /// <summary>
    /// Writes a name, or only its number when it was there before.
    /// </summary>
    /// <param name="name">The name.</param>
    private void Write(string name)
    {
        if (_names.TryGetValue(
            name,
            out int number
        ))
        {
            _writer.Write7BitEncodedInt(number);
            return;
        }

        _writer.Write7BitEncodedInt(_names.Count);
        _writer.Write(name);
        _names.Add(
            name,
            _names.Count
        );
    }
}
