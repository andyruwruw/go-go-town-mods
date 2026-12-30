using System;
using System.Collections.Generic;
using GoGoTownMods.SaveData.Core;

namespace GoGoTownMods.SaveData;

/// <summary>
/// Keeps a mod's changes out of the game's save file. The mod takes them out just before the game saves, and SaveData
/// puts them back right after, even when the mod or the save fails.
///
/// Use it inside a Saving handler, from <see cref="SaveDataEntry{T}.HoldOut"/>. Check <c>SaveDataApi.CanHoldOut</c>
/// before you add anything to a town that vanilla can't handle.
/// </summary>
public sealed class SaveHoldOut
{
    /// <summary>
    /// The undo steps, one for each change that is out, newest on top.
    /// </summary>
    private readonly Stack<Action> _putBack = new();

    /// <summary>
    /// The names of the groups that <see cref="TryTakeOutTogether"/> could not take out during this save.
    /// </summary>
    private readonly List<string> _leftIn = new();

    /// <summary>
    /// The log for failures, null while no save is in progress.
    /// </summary>
    private ISaveDataLog _log;

    /// <summary>
    /// The ID of the mod saved data the changes belong to, for the log.
    /// </summary>
    private string _owner;

    /// <summary>
    /// Creates an empty one, usable after <see cref="Begin"/>.
    /// </summary>
    internal SaveHoldOut()
    {
    }

    /// <summary>
    /// Number of changes that are out right now.
    /// </summary>
    public int Count => _putBack.Count;

    /// <summary>
    /// Takes one change out now and remembers how to put it back.
    ///
    /// If <paramref name="takeOut"/> throws, <paramref name="putBack"/> runs right away, so it has to cope with a
    /// change that only came out partly.
    /// </summary>
    /// <param name="takeOut">Removes the change from the game, right away.</param>
    /// <param name="putBack">
    /// Restores what <paramref name="takeOut"/> removed, once the game has collected its data.
    /// </param>
    public void TakeOut(
        Action takeOut,
        Action putBack
    )
    {
        if (takeOut == null)
        {
            throw new ArgumentNullException(nameof(takeOut));
        }

        if (putBack == null)
        {
            throw new ArgumentNullException(nameof(putBack));
        }

        RequireSaving();
        int before = _putBack.Count;
        _putBack.Push(putBack);
        try
        {
            takeOut();
        }
        catch
        {
            PutBackTo(before);
            throw;
        }
    }

    /// <summary>
    /// Takes out several changes that only make sense together. If one fails, all are put back, the player is warned,
    /// and this returns false.
    ///
    /// Call <see cref="PutBack"/> to drop the warning and take everything out another way.
    /// </summary>
    /// <param name="what">
    /// A short name for these changes, such as "the extra job slots", for the log and the warning.
    /// </param>
    /// <param name="takeOuts">Your code with the <see cref="TakeOut"/> calls.</param>
    public bool TryTakeOutTogether(
        string what,
        Action takeOuts
    )
    {
        if (takeOuts == null)
        {
            throw new ArgumentNullException(nameof(takeOuts));
        }

        RequireSaving();
        int before = _putBack.Count;
        try
        {
            takeOuts();
            return true;
        }
        catch (Exception ex)
        {
            _log.Error($"{_owner}: could not take {what} out of this save: {ExceptionText.Of(ex)}");
            PutBackTo(before);
            _leftIn.Add(what);
            return false;
        }
    }

    /// <summary>
    /// Puts everything back now, to start over within the same save. Returns how many changes could not be put back.
    /// </summary>
    public int PutBack()
    {
        _leftIn.Clear();
        return PutBackTo(0);
    }

    /// <summary>
    /// Number of changes that could not be put back during or after this save.
    /// </summary>
    internal int NotPutBack { get; private set; }

    /// <summary>
    /// Names of the changes that could not be taken out.
    /// </summary>
    internal IReadOnlyList<string> LeftIn => _leftIn;

    /// <summary>
    /// Opens it for one save, just before the Saving event.
    /// </summary>
    /// <param name="log">The log for failures during this save.</param>
    /// <param name="owner">The ID of the mod saved data the changes belong to, for the log.</param>
    internal void Begin(
        ISaveDataLog log,
        string owner
    )
    {
        _log = log;
        _owner = owner;
        _putBack.Clear();
        _leftIn.Clear();
        NotPutBack = 0;
    }

    /// <summary>
    /// Puts back everything that is still out and closes it until the next save.
    /// </summary>
    internal void End()
    {
        PutBackTo(0);
        _log = null;
    }

    /// <summary>
    /// Puts back the newest changes until only <paramref name="count"/> are out. Returns how many could not be put
    /// back.
    /// </summary>
    /// <param name="count">Number of the oldest changes that stay out.</param>
    internal int PutBackTo(int count)
    {
        int failed = 0;
        while (_putBack.Count > count)
        {
            Action putBack = _putBack.Pop();
            try
            {
                putBack();
            }
            catch (Exception ex)
            {
                failed++;
                NotPutBack++;
                _log.Error($"{_owner}: could not put a change back after saving: {ExceptionText.Of(ex)}");
            }
        }

        return failed;
    }

    /// <summary>
    /// Throws when no save is in progress for this mod.
    /// </summary>
    private void RequireSaving()
    {
        if (_log == null)
        {
            throw new InvalidOperationException("Changes can only be taken out while the game is saving, in a Saving handler.");
        }
    }
}
