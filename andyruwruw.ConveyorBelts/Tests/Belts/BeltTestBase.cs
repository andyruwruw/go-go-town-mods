using System;
using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>A network with fake machines and shorthands to lay it out and run it.</summary>
public abstract class BeltTestBase
{
    protected const float Frame = 0.25f;

    protected BeltTestBase()
    {
        Flow = new BeltFlow(Network);
    }

    protected static Cell At(
        int x,
        int y
    )
    {
        return new Cell(
            0,
            x,
            y
        );
    }

    /// <summary>Builds a piece, or turns one of the same kind. Another kind there is deleted first.</summary>
    protected static Belt Place(
        BeltNetwork network,
        Cell cell,
        BeltKind kind,
        Direction facing
    )
    {
        Belt old = network.At(cell);
        if (old?.Kind == kind)
        {
            return network.Put(
                old.Id,
                kind,
                cell,
                facing,
                old.Setup
            );
        }

        int id = (network.Belts.LastOrDefault()?.Id ?? 100) + 1;
        while (network.Find(id) != null)
        {
            id++;
        }

        if (old != null)
        {
            network.Remove(old.Id);
        }

        return network.Put(
            id,
            kind,
            cell,
            facing,
            new PieceSetup
            {
                Amount = StackSizes.At(
                    kind,
                    StackSizes.DefaultIndex(kind)
                ),
            }
        );
    }

    /// <summary>Changes the settings of a piece, as if the game had just told about them.</summary>
    protected static void SetUp(
        BeltNetwork network,
        Belt belt,
        PieceSetup setup
    )
    {
        network.Put(
            belt.Id,
            belt.Kind,
            belt.Cell,
            belt.Facing,
            setup
        );
    }

    protected static void SetLook(
        BeltNetwork network,
        Belt belt,
        int look
    )
    {
        SetUp(
            network,
            belt,
            new PieceSetup
            {
                Look = look,
                Amount = belt.Setup.Amount,
                Items = belt.Setup.Items,
            }
        );
    }

    protected static void SetItem(
        BeltNetwork network,
        Belt belt,
        Side side,
        string item
    )
    {
        Dictionary<Side, string> items = belt.Setup.Items.Where(set => set.Key != side).ToDictionary(
            set => set.Key,
            set => set.Value
        );
        if (item != null)
        {
            items[side] = item;
        }

        SetUp(
            network,
            belt,
            new PieceSetup
            {
                Look = belt.Setup.Look,
                Amount = belt.Setup.Amount,
                Items = items,
            }
        );
    }

    protected static string[] Repeat(
        string item,
        int count
    )
    {
        return Enumerable.Repeat(
            item,
            count
        ).ToArray();
    }

    protected static T[] All<T>()
        where T : struct, Enum
    {
        return Enum.GetValues<T>();
    }

    protected BeltNetwork Network { get; } = new();

    protected FakeMachines Machines { get; } = new();

    protected BeltFlow Flow { get; }

    protected Belt Place(
        int x,
        int y,
        BeltKind kind,
        Direction facing
    )
    {
        return Place(
            Network,
            At(
                x,
                y
            ),
            kind,
            facing
        );
    }

    protected void SetExit(
        Belt belt,
        Side side
    )
    {
        SetLook(
            Network,
            belt,
            side == Side.Right ? 1 : 0
        );
    }

    protected void SetAmount(
        Belt belt,
        int amount
    )
    {
        SetUp(
            Network,
            belt,
            new PieceSetup
            {
                Amount = amount,
            }
        );
    }

    protected void Run(float seconds)
    {
        for (float time = 0f; time < seconds; time += Frame)
        {
            Flow.Step(
                Frame,
                Frame,
                Machines
            );
        }
    }

    /// <summary>Puts items on pieces the way a loaded save does.</summary>
    protected void Carry(params (int X, int Y, string Item, int Count)[] items)
    {
        Dictionary<int, BeltState> states = Network.Save();
        foreach ((int x, int y, string item, int count) in items)
        {
            int id = Network.At(At(
                x,
                y
            )).Id;
            states.TryAdd(
                id,
                new BeltState()
            );
            states[id].Item = item;
            states[id].Count = count;
        }

        Reload(states);
    }

    /// <summary>Loads states and creates all pieces again, as the game does with a save.</summary>
    protected void Reload(Dictionary<int, BeltState> states)
    {
        List<Belt> belts = Network.Belts.ToList();
        Network.Load(states);
        foreach (Belt belt in belts)
        {
            Network.Put(
                belt.Id,
                belt.Kind,
                belt.Cell,
                belt.Facing,
                belt.Setup
            );
        }
    }

    protected string Carried(
        int x,
        int y
    )
    {
        BeltItem item = Network.At(At(
            x,
            y
        )).Item;
        return item == null ? "-" : item.Count == 1 ? item.Name : $"{item.Count} {item.Name}";
    }
}
