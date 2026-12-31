using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.MoreServiceEmployees.Core;
using Xunit;

namespace GoGoTownMods.Tests.MoreServiceEmployees;

public class WaitingAssignmentsTests
{
    private static int[] WorkersOf(IEnumerable<SlotAssignment> assignments)
    {
        return assignments.Select(assignment => assignment.WorkerId).ToArray();
    }

    [Fact]
    public void NothingInSlotsYet_KeepsEveryWaitingWorker()
    {
        var waiting = new[]
        {
            new SlotAssignment(
                1,
                100,
                11
            ),
            new SlotAssignment(
                1,
                101,
                12
            ),
        };

        Assert.Equal(
            new[] { 11, 12 },
            WorkersOf(WaitingAssignments.Merge(
                new SlotAssignment[0],
                waiting
            ))
        );
    }

    [Fact]
    public void WaitingWorker_IsDropped_WhenItOrItsSlotIsTaken()
    {
        var current = new[]
        {
            new SlotAssignment(
                1,
                100,
                11
            ),
            new SlotAssignment(
                2,
                100,
                12
            ),
        };
        var waiting = new[]
        {
            // The worker has another extra slot now.
            new SlotAssignment(
                1,
                102,
                11
            ),
            // Someone else has the slot.
            new SlotAssignment(
                2,
                100,
                13
            ),
            // The same slot GUID in another building.
            new SlotAssignment(
                3,
                100,
                14
            ),
        };

        Assert.Equal(
            new[] { 11, 12, 14 },
            WorkersOf(WaitingAssignments.Merge(
                current,
                waiting
            ))
        );
    }

    [Fact]
    public void OnlyWaitingCouriers_LoseTheirOrder()
    {
        var current = new SlotAssignment(
            1,
            100,
            11
        )
        {
            Courier = new CourierWork(),
        };
        var waiting = new SlotAssignment(
            1,
            101,
            12
        )
        {
            Courier = new CourierWork(),
        };

        List<SlotAssignment> merged = WaitingAssignments.Merge(
            new[] { current },
            new[] { waiting }
        );

        Assert.Same(
            current,
            merged[0]
        );
        Assert.Null(merged[1].Courier);
        Assert.NotNull(waiting.Courier);
    }
}
