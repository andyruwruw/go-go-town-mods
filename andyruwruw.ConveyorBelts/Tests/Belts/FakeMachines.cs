using System;
using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>Machines as plain item lists: grabbers take the first item, belts add up to a capacity.</summary>
public sealed class FakeMachines : IMachines
{
    private readonly Dictionary<Cell, List<string>> _contents = new();
    private readonly Dictionary<Cell, int> _capacity = new();

    public int Calls { get; private set; }

    /// <summary>How far items travel until a machine takes them. 0 hands them over as soon as they leave.</summary>
    public float Wall { get; set; }

    /// <summary>True while nobody has found the machines' walls yet.</summary>
    public bool IsWallUnknown { get; set; }

    public IEnumerable<string> AllItems => _contents.Values.SelectMany(contents => contents);

    public List<string> Add(
        Cell cell,
        int capacity,
        params string[] items
    )
    {
        List<string> contents = items.ToList();
        _contents[cell] = contents;
        _capacity[cell] = capacity;
        return contents;
    }

    public int RoomFor(
        Cell belt,
        Cell machine,
        string itemName,
        int count
    )
    {
        Calls++;
        return _contents.TryGetValue(
            machine,
            out List<string> contents
        ) ? Math.Clamp(
            _capacity[machine] - contents.Count,
            0,
            count
        ) : 0;
    }

    public float? WallAt(
        Cell belt,
        Cell machine
    )
    {
        return _contents.ContainsKey(machine) && !IsWallUnknown ? Wall : null;
    }

    public int TryInsert(
        Cell belt,
        Cell machine,
        string itemName,
        int count
    )
    {
        Calls++;
        if (!_contents.TryGetValue(
            machine,
            out List<string> contents
        ))
        {
            return 0;
        }

        int taken = Math.Clamp(
            _capacity[machine] - contents.Count,
            0,
            count
        );
        contents.AddRange(Enumerable.Repeat(
            itemName,
            taken
        ));
        return taken;
    }

    public string TryTake(
        Cell belt,
        Cell machine,
        string filter
    )
    {
        Calls++;
        if (!_contents.TryGetValue(
            machine,
            out List<string> contents
        ))
        {
            return null;
        }

        string item = contents.FirstOrDefault(name => filter == null || name == filter);
        if (item != null)
        {
            contents.Remove(item);
        }

        return item;
    }
}
