using System;
using System.IO;

namespace GoGoTownMods.SaveData.Core.Towns;

/// <summary>
/// Imports the host's town on a guest's machine, from the blocks <see cref="TownFeed"/> sends.
///
/// Nothing is written until all of the town has arrived and was checked.
/// </summary>
internal sealed class TownImport
{
    /// <summary>
    /// The button's text while no import runs.
    /// </summary>
    public const string IdleLabel = "IMPORT THIS TOWN";

    /// <summary>
    /// Shown when the town is in the game's list.
    /// </summary>
    public const string DoneLabel = "TOWN IMPORTED";

    /// <summary>
    /// Shown when the town is saved but the game could not be told.
    /// </summary>
    public const string DoneAfterRestartLabel = "IMPORTED, RESTART TO SEE IT";

    /// <summary>
    /// Shown when the host lacks the mod, has the setting off, or doesn't let this player manage the town.
    /// </summary>
    public const string AskHostLabel = "ASK THE HOST TO ALLOW THIS";

    /// <summary>
    /// Shown when the host's town is new.
    /// </summary>
    public const string NotSavedLabel = "HOST HAS NOT SAVED YET";

    /// <summary>
    /// Shown when this player has too many towns.
    /// </summary>
    public const string NoRoomLabel = "NO ROOM FOR ANOTHER TOWN";

    /// <summary>
    /// Shown for everything the player can only try again.
    /// </summary>
    public const string FailedLabel = "IMPORT FAILED, TRY AGAIN";

    /// <summary>
    /// Number of times the guest asks for the same block before it gives up.
    /// </summary>
    public const int MaxTries = 6;

    /// <summary>
    /// The time the guest waits for the next block before it asks again, in milliseconds.
    /// </summary>
    public const long MillisecondsBeforeRetry = 5000;

    /// <summary>
    /// The most blocks a town may have, 60 MB, so a broken host can't fill the memory.
    /// </summary>
    public const int MaxBlocks = 20_000;

    /// <summary>
    /// Saves the imported town on this machine.
    /// </summary>
    private readonly ITownStore _towns;

    /// <summary>
    /// The log for the outcome.
    /// </summary>
    private readonly ISaveDataLog _log;

    /// <summary>
    /// All blocks so far, or null when no import runs.
    /// </summary>
    private MemoryStream _received;

    /// <summary>
    /// The number of this import, counted since the game started.
    /// </summary>
    private int _import;

    /// <summary>
    /// The number of the block that is needed next.
    /// </summary>
    private int _next;

    /// <summary>
    /// Number of times <see cref="_next"/> has been asked for.
    /// </summary>
    private int _tries;

    /// <summary>
    /// The time to ask again if nothing arrives.
    /// </summary>
    private long _askAgainAt;

    /// <summary>
    /// True when there is something to tell the host, without waiting for <see cref="_askAgainAt"/>.
    /// </summary>
    private bool _askNow;

    /// <summary>
    /// True while the button says that the import worked.
    /// </summary>
    private bool _isDone;

    /// <summary>
    /// Creates the import for this machine, usable any number of times.
    /// </summary>
    /// <param name="towns">Saves the imported town on this machine.</param>
    /// <param name="log">The log for the outcome.</param>
    public TownImport(
        ITownStore towns,
        ISaveDataLog log
    )
    {
        _towns = towns;
        _log = log;
    }

    /// <summary>
    /// Returns the button's text for a refusal, also for reasons this version doesn't know.
    /// </summary>
    /// <param name="problem">The host's reason.</param>
    private static string LabelFor(TownProblem problem)
    {
        return problem switch
        {
            TownProblem.NotAllowed => AskHostLabel,
            TownProblem.NotSaved => NotSavedLabel,
            _ => FailedLabel,
        };
    }

    /// <summary>
    /// True from the button press until the town is saved or the import has failed.
    /// </summary>
    public bool IsRunning { get; private set; }

    /// <summary>
    /// The button's current text.
    /// </summary>
    public string Label { get; private set; } = IdleLabel;

    /// <summary>
    /// Starts an import when the player presses the button. Does nothing while one runs, or while the button still
    /// shows success.
    /// </summary>
    /// <param name="hostOffersIt">False when there is no host to ask.</param>
    public void Start(bool hostOffersIt)
    {
        if (IsRunning || _isDone)
        {
            return;
        }

        if (!hostOffersIt)
        {
            _log.Info("This town can't be imported. The host needs SaveData with LET GUESTS IMPORT TOWN on, and must let you manage the town.");
            Label = AskHostLabel;
        }
        else if (!_towns.HasRoom)
        {
            Label = NoRoomLabel;
        }
        else
        {
            _log.Info("Importing the host's town.");
            IsRunning = true;
            _received = new MemoryStream();
            _import++;
            _next = 0;
            _tries = 0;
            _askNow = true;
            ShowProgress(1);
        }
    }

    /// <summary>
    /// Takes in what the host sent, skipping blocks that arrive twice or out of order.
    /// </summary>
    /// <param name="part">The host's message.</param>
    public void Take(TownPart part)
    {
        if (!IsRunning || part.Import != _import)
        {
            return;
        }

        if (part.Problem != TownProblem.None)
        {
            _log.Info($"The host did not send its town: {part.Problem}.");
            End(LabelFor(part.Problem));
            return;
        }

        if (part.Number != _next || part.Data == null || part.Count > MaxBlocks)
        {
            return;
        }

        _received.Write(part.Data);
        _next++;
        _tries = 0;
        _askNow = true;
        if (_next < part.Count)
        {
            ShowProgress(part.Count);
        }
        else
        {
            Finish();
        }
    }

    /// <summary>
    /// Returns the message to send now or null, and fails the import after too many tries without an answer.
    /// </summary>
    /// <param name="now">A running clock in milliseconds.</param>
    public TownAsk Next(long now)
    {
        if (!_askNow)
        {
            if (!IsRunning || now < _askAgainAt)
            {
                return null;
            }

            if (_tries == MaxTries)
            {
                Stop();
                return null;
            }
        }

        _askNow = false;
        _tries++;
        _askAgainAt = now + MillisecondsBeforeRetry;
        return new TownAsk
        {
            Import = _import,
            Next = _next,
        };
    }

    /// <summary>
    /// Ends a running import without saving anything, because the host is gone or no longer answers.
    /// </summary>
    public void Stop()
    {
        if (IsRunning)
        {
            _log.Warning("The host stopped sending its town. Nothing was saved.");
            End(FailedLabel);
        }

        _askNow = false;
    }

    /// <summary>
    /// Changes the button's text back to its own when the player opens the menu again.
    /// </summary>
    public void ForgetResult()
    {
        if (!IsRunning)
        {
            _isDone = false;
            Label = IdleLabel;
        }
    }

    /// <summary>
    /// Puts the progress on the button.
    /// </summary>
    /// <param name="count">Number of blocks the whole town has.</param>
    private void ShowProgress(int count)
    {
        Label = $"IMPORTING {100L * _next / count}%";
    }

    /// <summary>
    /// Checks the town once all of it has arrived, and saves it.
    /// </summary>
    private void Finish()
    {
        try
        {
            TownPackage town = TownPackage.FromBytes(_received.ToArray());
            if (town == null)
            {
                _log.Warning("The host's town arrived damaged. Nothing was saved.");
                End(FailedLabel);
                return;
            }

            string name = _towns.Add(
                town,
                out bool isListed
            );
            _log.Info($"The host's town is now yours too, in the folder {name}.");
            _isDone = true;
            End(isListed ? DoneLabel : DoneAfterRestartLabel);
        }
        catch (Exception ex)
        {
            _log.Error($"Could not save the host's town. {ExceptionText.Of(ex)}");
            End(FailedLabel);
        }
    }

    /// <summary>
    /// Ends the import and frees what was received.
    /// </summary>
    /// <param name="label">The outcome, for the button.</param>
    private void End(string label)
    {
        IsRunning = false;
        _received = null;
        Label = label;
    }
}
