using System;
using System.Linq;
using GoGoTownMods.SaveData.Core.Props;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Props;

/// <summary>Actors of mods wait until the guest has said which types they have.</summary>
public sealed class GuestActorsTests
{
    private readonly GuestActors _guest = new();

    [Fact]
    public void UntilTheGuestAnswers_NothingIsSent()
    {
        Assert.False(Send(
            1,
            "mod/belt"
        ));
        Assert.True(_guest.IsWithheld(1));
        Assert.True(_guest.TryWithholdComponent(
            1,
            5
        ));
    }

    [Fact]
    public void TypesTheGuestHas_AreSentInOrder_WithTheirComponents()
    {
        Send(
            9,
            "mod/belt"
        );
        Send(
            4,
            "other/lamp"
        );
        Send(
            2,
            "mod/belt"
        );
        _guest.TryWithholdComponent(
            9,
            5
        );
        _guest.TryWithholdComponent(
            9,
            3
        );
        _guest.TryForgetComponent(
            9,
            5
        );

        var released = _guest.Release(new[] { "mod/belt" });

        Assert.Equal(
            new[] { 9, 2 },
            released.Select(actor => actor.Id)
        );
        Assert.Equal(
            new[] { 3 },
            released[0].Components
        );
        Assert.Equal(
            new[] { 4 },
            _guest.Withheld
        );
    }

    [Fact]
    public void AfterTheAnswer_KnownTypesPass_AndOthersStillWait()
    {
        _guest.Release(new[] { "mod/belt" });

        Assert.True(Send(
            1,
            "mod/belt"
        ));
        Assert.False(_guest.TryWithholdComponent(
            1,
            5
        ));
        Assert.False(_guest.TryForgetComponent(
            1,
            5
        ));
        Assert.False(Send(
            2,
            "other/lamp"
        ));
    }

    [Fact]
    public void AnActorThatIsGone_IsNeverSent()
    {
        Send(
            1,
            "mod/belt"
        );
        _guest.Forget(1);

        Assert.Empty(_guest.Release(new[] { "mod/belt" }));
    }

    [Fact]
    public void WhatWasTakenOutOfAnUnknownObject_IsSent_AndEverythingElseWaits()
    {
        Send(
            1,
            "mod/crate"
        );
        foreach (int item in new[] { 5, 4, 3, 2 })
        {
            _guest.TryWithhold(new WithheldActor
            {
                Id = item,
                Type = "mod/crate",
                IsPart = true,
            });
        }

        _guest.TryWithholdComponent(
            4,
            7
        );

        // 5 was sold, 4 lies on the floor, 3 is in another mod's crate, and 2 is where it was.
        var released = _guest.ReleaseMoved(
            id => id != 5,
            id => id switch
            {
                4 => null,
                3 => "other/crate",
                2 => "mod/crate",
                _ => throw new InvalidOperationException($"{id} can't have moved"),
            }
        );

        WithheldActor sent = Assert.Single(released);
        Assert.Equal(
            4,
            sent.Id
        );
        Assert.Equal(
            new[] { 7 },
            sent.Components
        );
        Assert.False(_guest.IsWithheld(4));
        Assert.Equal(
            new[] { 5, 3, 2 }.OrderBy(id => id),
            _guest.Withheld.Where(id => id != 1).OrderBy(id => id)
        );
        Assert.Equal(
            new[] { 3 },
            _guest.Release(new[] { "other/crate" }).Select(actor => actor.Id)
        );
    }

    [Fact]
    public void AnActorTheGameSendsTwice_IsReleasedOnce()
    {
        Send(
            1,
            "mod/belt"
        );
        Send(
            1,
            "mod/belt"
        );

        Assert.Single(_guest.Release(new[] { "mod/belt" }));
        Assert.Empty(_guest.Release(Array.Empty<string>()));
    }

    private bool Send(
        int id,
        string type
    )
    {
        return !_guest.TryWithhold(new WithheldActor
        {
            Id = id,
            Type = type,
        });
    }
}
