using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using GoGoTownMods.SaveData.Core;
using GoGoTownMods.SaveData.Core.Serialization;

namespace GoGoTownMods.SaveData;

/// <summary>
/// One mod's typed saved data, stored with each save and given back when it loads. Mods get it from
/// <c>SaveDataApi.Open</c>.
///
/// Read and change <see cref="Value"/> whenever you like. It holds the data of the town being played, or the default
/// when nothing is stored for it.
///
/// Use <see cref="Loaded"/> to react when a town starts, and <see cref="Saving"/> to update <see cref="Value"/> or take
/// changes out of the game before it saves. <see cref="LoadFailed"/> and <see cref="SaveFailed"/> tell you when
/// something went wrong. Main thread only.
/// </summary>
public sealed class SaveDataEntry<T> : IOpenEntry
{
    /// <summary>
    /// Raised when the game is about to save.
    ///
    /// Copy what your mod tracks into <see cref="Value"/> here, and take changes vanilla can't handle out of the game
    /// with <see cref="HoldOut"/>. If a handler throws, everything it took out is put back, the game still saves, and
    /// <see cref="SaveFailed"/> is raised.
    /// </summary>
    public event Action<T> Saving;

    /// <summary>
    /// Raised when the game has collected its data for the save, also when that failed. Changes taken out with
    /// <see cref="HoldOut"/> are back by now.
    /// </summary>
    public event Action Saved;

    /// <summary>
    /// Raised when your data could not be loaded. SaveData has already logged the error and kept the stored data.
    ///
    /// When the data can't be read, this comes before <see cref="Loaded"/>, and <see cref="Value"/> holds the default,
    /// which you can still change. When a <see cref="Loaded"/> handler of yours throws, it comes right after.
    /// </summary>
    public event Action<SaveDataError> LoadFailed;

    /// <summary>
    /// Raised when your data or your changes could not be handled correctly in a save. The game's own save is not
    /// affected, and SaveData has already logged the error.
    ///
    /// It comes just before <see cref="Saved"/>, or shortly after when the file could not be written.
    /// </summary>
    public event Action<SaveDataError> SaveFailed;

    /// <summary>
    /// The options the data was opened with, or the defaults.
    /// </summary>
    private readonly SaveDataOptions<T> _options;

    /// <summary>
    /// Hosts this data: the save lifecycle, serializer, and logging.
    /// </summary>
    private readonly IEntryHost _host;

    /// <summary>
    /// The handlers of <see cref="Loaded"/>, or null when there are none.
    /// </summary>
    private Action<T> _loaded;

    /// <summary>
    /// The value behind <see cref="Value"/>; only valid while <see cref="_hasValue"/> is true.
    /// </summary>
    private T _value;

    /// <summary>
    /// False until the value is loaded, set, or created on first use.
    /// </summary>
    private bool _hasValue;

    /// <summary>
    /// The text last loaded or stored, used when serializing fails.
    /// </summary>
    private string _lastStored;

    /// <summary>
    /// The text this town was loaded with, also when it could not be read, or null when there was none.
    /// </summary>
    private string _loadedText;

    /// <summary>
    /// True when saves of this town keep <see cref="_keptData"/> instead of the current value.
    /// </summary>
    private bool _isKept;

    /// <summary>
    /// The text saves keep unchanged while <see cref="_isKept"/> is true, or null to store nothing.
    /// </summary>
    private string _keptData;

    /// <summary>
    /// The reason this town's data could not be read, or null, until <see cref="LoadFailed"/> is raised with it.
    /// </summary>
    private SaveDataError _readError;

    /// <summary>
    /// True once <see cref="Loaded"/> was raised for this town.
    /// </summary>
    private bool _isLoaded;

    /// <summary>
    /// The errors of the save in progress, for <see cref="SaveFailed"/> once the mod's changes are back.
    /// </summary>
    private readonly List<SaveDataError> _saveErrors = new();

    /// <summary>
    /// True when a <see cref="Saving"/> handler threw during the last save.
    /// </summary>
    private bool _savingFailed;

    /// <summary>
    /// Creates the data. It takes part in saves and loads once the host has registered it.
    /// </summary>
    /// <param name="modId">The plugin GUID of the mod that owns the data.</param>
    /// <param name="key">Names the data when a mod stores more than one, null or empty for the main one.</param>
    /// <param name="options">Null for the defaults.</param>
    /// <param name="host">Hosts the data: the save lifecycle, serializer, and logging.</param>
    internal SaveDataEntry(
        string modId,
        string key,
        SaveDataOptions<T> options,
        IEntryHost host
    )
    {
        ModId = modId;
        Key = string.IsNullOrEmpty(key) ? null : key;
        Id = EntryRegistry.IdFor(
            modId,
            key
        );
        _options = options ?? new SaveDataOptions<T>();
        _host = host;
    }

    /// <summary>
    /// The mod ID the data was opened with, normally your plugin GUID.
    /// </summary>
    public string ModId { get; }

    /// <summary>
    /// The key the data was opened with, or null for the mod's main data.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// The ID the data is stored under: the mod ID, or "modId/key".
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// True when <see cref="Value"/> was read from the save that is loaded.
    /// </summary>
    public bool HasSavedData { get; private set; }

    /// <summary>
    /// How the running town was started, or null before the first one and while another one is loading.
    /// </summary>
    public WorldLoadKind? World { get; private set; }

    /// <summary>
    /// Takes changes out of the game for one save and puts them back after. Only usable inside a <see cref="Saving"/>
    /// handler.
    /// </summary>
    public SaveHoldOut HoldOut { get; } = new();

    /// <summary>
    /// The newest error from the last load or save of this data, or null when that worked.
    /// </summary>
    public SaveDataError LastError { get; private set; }

    /// <summary>
    /// The data type this was opened with.
    /// </summary>
    Type IOpenEntry.ValueType => typeof(T);

    /// <summary>
    /// True when a <see cref="Saving"/> handler threw during the last save.
    /// </summary>
    bool IOpenEntry.SavingFailed => _savingFailed;

    /// <summary>
    /// Raised when a town has started and <see cref="Value"/> holds its data.
    ///
    /// Subscribing while a town is running calls the handler right away. If a handler throws, saves keep the stored
    /// data unchanged until the town is loaded again.
    /// </summary>
    public event Action<T> Loaded
    {
        add
        {
            _loaded += value;
            if (_isLoaded && value != null)
            {
                RaiseLoaded(value);
            }
        }

        remove
        {
            _loaded -= value;
        }
    }

    /// <summary>
    /// The data for the town being played, never null. Setting null resets it to the default.
    /// </summary>
    public T Value
    {
        get
        {
            if (!_hasValue)
            {
                _value = CreateDefault();
                _hasValue = true;
            }

            return _value;
        }

        set
        {
            _value = value == null ? CreateDefault() : value;
            _hasValue = true;
        }
    }

    /// <summary>
    /// Replaces <see cref="Value"/> with a fresh default.
    /// </summary>
    public void Reset()
    {
        Value = CreateDefault();
    }

    /// <summary>
    /// Raises <see cref="Saving"/> and returns the text to store, or the last stored text when serializing fails.
    /// </summary>
    string IOpenEntry.BeginSave()
    {
        _savingFailed = false;
        _saveErrors.Clear();
        if (World.HasValue && !_isLoaded)
        {
            // The mod doesn't know this town yet, so its handlers would write what it had before over the new data.
            T waiting = _value;
            bool hadValue = _hasValue;
            _hasValue = false;
            RaiseSaving();
            _value = waiting;
            _hasValue = hadValue;
            return _loadedText;
        }

        RaiseSaving();
        if (_isKept)
        {
            return _keptData;
        }

        try
        {
            string stored = EntryEnvelope.Wrap(
                _options.Version,
                _host.Serializer.ToNode(
                    typeof(T),
                    Value
                )
            );
            _lastStored = stored;
            _host.Log.Detail($"{Id}: {stored.Length} characters stored.");
            return stored;
        }
        catch (Exception ex)
        {
            string message = $"Could not serialize {typeof(T).Name}: {ex.Message}";
            _saveErrors.Add(new SaveDataError(
                SaveDataProblem.NotSerializable,
                message,
                ex
            ));
            _host.Log.Error(_lastStored != null
                ? $"{Id}: {message}. This save keeps the data from the last time it worked."
                : $"{Id}: {message}. Nothing is stored for this save.");
            return _lastStored;
        }
    }

    /// <summary>
    /// Raises <see cref="SaveFailed"/> for each error of this save, then <see cref="Saved"/>.
    /// </summary>
    void IOpenEntry.EndSave()
    {
        foreach (string what in HoldOut.LeftIn)
        {
            _saveErrors.Add(new SaveDataError(
                SaveDataProblem.HoldOutFailed,
                $"Could not take {what} out of the save."
            ));
        }

        if (HoldOut.NotPutBack > 0)
        {
            _saveErrors.Add(new SaveDataError(
                SaveDataProblem.HoldOutFailed,
                $"{HoldOut.NotPutBack} changes could not be put back after the save."
            ));
        }

        if (!_isKept)
        {
            LastError = null;
        }

        foreach (SaveDataError error in _saveErrors.ToArray())
        {
            Report(
                error,
                SaveFailed,
                nameof(SaveFailed)
            );
        }

        if (Saved == null)
        {
            return;
        }

        foreach (Action handler in Saved.GetInvocationList())
        {
            try
            {
                handler();
            }
            catch (Exception ex)
            {
                _host.Log.Error($"{Id}: a {nameof(Saved)} handler failed: {ExceptionText.Of(ex)}");
            }
        }
    }

    /// <summary>
    /// Raises <see cref="SaveFailed"/> for a file that could not be written.
    /// </summary>
    /// <param name="error">The error.</param>
    void IOpenEntry.ReportNotWritten(SaveDataError error)
    {
        Report(
            error,
            SaveFailed,
            nameof(SaveFailed)
        );
    }

    /// <summary>
    /// Forgets the town that is about to go away. <see cref="Value"/> is the default until the next one has started.
    /// </summary>
    void IOpenEntry.LeaveWorld()
    {
        Forget();
    }

    /// <summary>
    /// Takes in the data of the town that started, without telling the mod yet.
    /// </summary>
    /// <param name="data">The text stored with the loaded save, or null when there is none.</param>
    /// <param name="kind">Whether the town was loaded from a save, is new, or belongs to another player.</param>
    /// <param name="error">The reason the town's mod data could not be read, or null when it was.</param>
    void IOpenEntry.TakeIn(
        string data,
        WorldLoadKind kind,
        SaveDataError error
    )
    {
        Forget();
        World = kind;
        _loadedText = data;
        if (data != null && TryRead(
            data,
            out T value,
            out error
        ))
        {
            Value = value;
            HasSavedData = true;
            _lastStored = data;
        }
        else
        {
            Value = CreateDefault();
        }

        _readError = error;
    }

    /// <summary>
    /// Raises <see cref="LoadFailed"/> if the data could not be read, then <see cref="Loaded"/>.
    /// </summary>
    void IOpenEntry.RaiseLoaded()
    {
        if (_readError != null)
        {
            Report(
                _readError,
                LoadFailed,
                nameof(LoadFailed)
            );
        }

        _isLoaded = true;
        if (_loaded != null)
        {
            foreach (Action<T> handler in _loaded.GetInvocationList())
            {
                RaiseLoaded(handler);
            }
        }
    }

    /// <summary>
    /// Drops everything that belongs to one town.
    /// </summary>
    private void Forget()
    {
        World = null;
        HasSavedData = false;
        LastError = null;
        _loadedText = null;
        _lastStored = null;
        _isKept = false;
        _keptData = null;
        _readError = null;
        _isLoaded = false;
        _value = default;
        _hasValue = false;
    }

    /// <summary>
    /// Makes a starting value with <see cref="SaveDataOptions{T}.CreateDefault"/>, or an empty one without it.
    /// </summary>
    private T CreateDefault()
    {
        if (_options.CreateDefault != null)
        {
            T made = _options.CreateDefault();
            if (made != null)
            {
                return made;
            }
        }

        return (T)_host.Serializer.CreateDefault(typeof(T));
    }

    /// <summary>
    /// Calls the <see cref="Saving"/> handlers. What a handler that throws took out is put back.
    /// </summary>
    private void RaiseSaving()
    {
        if (Saving == null)
        {
            return;
        }

        foreach (Action<T> handler in Saving.GetInvocationList())
        {
            int before = HoldOut.Count;
            SaveDataError error = Invoke(
                handler,
                nameof(Saving)
            );
            if (error != null)
            {
                _savingFailed = true;
                _saveErrors.Add(error);
                HoldOut.PutBackTo(before);
            }
        }
    }

    /// <summary>
    /// Calls one <see cref="Loaded"/> handler. If it throws, saves keep the stored text unchanged.
    /// </summary>
    /// <param name="handler">The handler to call.</param>
    private void RaiseLoaded(Action<T> handler)
    {
        // Taken now, because the handler may save before it fails.
        string stored = _lastStored ?? _loadedText;
        SaveDataError error = Invoke(
            handler,
            nameof(Loaded)
        );
        if (error != null)
        {
            Keep(stored);
            Report(
                error,
                LoadFailed,
                nameof(LoadFailed)
            );
        }
    }

    /// <summary>
    /// Makes saves of this town keep a text unchanged, because the mod did not take over its data.
    /// </summary>
    /// <param name="data">The text to keep, or null when there is none, so nothing is stored.</param>
    private void Keep(string data)
    {
        if (_isKept)
        {
            return;
        }

        _isKept = true;
        _keptData = data;
        _host.Log.Warning(data == null
            ? $"{Id}: its data was not set up for this town, so nothing is stored for it until the town is loaded again."
            : $"{Id}: its stored data was not applied, so saves keep that data unchanged; changes made now are not stored.");
    }

    /// <summary>
    /// Reads stored text, upgrading older data first, or returns false when it can't be read.
    /// </summary>
    /// <param name="data">The text stored with the loaded save.</param>
    /// <param name="value">The value that was read.</param>
    /// <param name="error">The reason it can't be read, or null when the method returns true.</param>
    private bool TryRead(
        string data,
        out T value,
        out SaveDataError error
    )
    {
        value = default;
        error = null;
        if (!EntryEnvelope.TryUnwrap(
            data,
            out int version,
            out JsonNode node
        ))
        {
            error = Unreadable(
                data,
                "it is not JSON",
                null
            );
            return false;
        }

        if (version > _options.Version)
        {
            string kept = _host.KeepUnreadable(
                Id,
                data
            );
            _host.Log.Warning($"{Id}: this save was written by a newer version of the mod (data version {version}, this one knows {_options.Version}). Reading what it can; the original is kept at {kept ?? "(could not keep a copy)"}.");
            if (kept == null)
            {
                Keep(data);
            }
        }

        try
        {
            if (version < _options.Version && _options.Upgrade != null)
            {
                node = _options.Upgrade(
                    version,
                    node
                );
                _host.Log.Detail($"{Id}: upgraded stored data from version {version} to {_options.Version}.");
            }

            object read = node == null ? null : _host.Serializer.FromNode(
                typeof(T),
                node
            );
            value = read == null ? CreateDefault() : (T)read;
            return true;
        }
        catch (Exception ex)
        {
            error = Unreadable(
                data,
                ex.Message,
                ex
            );
            return false;
        }
    }

    /// <summary>
    /// Keeps a copy of stored text that can't be read, and returns the error for <see cref="LoadFailed"/>.
    /// </summary>
    /// <param name="data">The text that could not be read.</param>
    /// <param name="reason">The reason, for the message.</param>
    /// <param name="exception">The exception behind it, or null.</param>
    private SaveDataError Unreadable(
        string data,
        string reason,
        Exception exception
    )
    {
        string message = $"Stored data could not be read as {typeof(T).Name}: {reason}";
        string kept = _host.KeepUnreadable(
            Id,
            data
        );
        _host.Log.Error($"{Id}: {message}. Starting from the default; the stored data is kept at {kept ?? "(could not keep a copy)"}.");
        if (kept == null)
        {
            Keep(data);
        }

        return new SaveDataError(
            SaveDataProblem.DataUnreadable,
            message,
            exception
        );
    }

    /// <summary>
    /// Calls one handler with the current value. Returns null, or the error when it threw.
    /// </summary>
    /// <param name="handler">The handler to call.</param>
    /// <param name="eventName">The name of the event, for the messages.</param>
    private SaveDataError Invoke(
        Action<T> handler,
        string eventName
    )
    {
        try
        {
            handler(Value);
            return null;
        }
        catch (Exception ex)
        {
            _host.Log.Error($"{Id}: a {eventName} handler failed: {ExceptionText.Of(ex)}");
            return new SaveDataError(
                SaveDataProblem.HandlerFailed,
                $"A {eventName} handler failed: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Remembers an error and passes it to the mod.
    /// </summary>
    /// <param name="error">The error, which is already in the log.</param>
    /// <param name="handlers">The handlers of the event to raise, or null.</param>
    /// <param name="eventName">The name of that event, for the log.</param>
    private void Report(
        SaveDataError error,
        Action<SaveDataError> handlers,
        string eventName
    )
    {
        LastError = error;
        if (handlers == null)
        {
            return;
        }

        foreach (Action<SaveDataError> handler in handlers.GetInvocationList())
        {
            try
            {
                handler(error);
            }
            catch (Exception ex)
            {
                _host.Log.Error($"{Id}: a {eventName} handler failed: {ExceptionText.Of(ex)}");
            }
        }
    }
}
