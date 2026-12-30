using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.SaveData;
using GoGoTownMods.SaveData.Core.Serialization;

namespace GoGoTownMods.Tests.SaveData.Api;

internal sealed class FakeEntryHost : IEntryHost
{
    public FakeLog FakeLog { get; } = new();

    public SaveDataSerializer Serializer { get; } = new();

    public List<IOpenEntry> Registered { get; } = new();

    public List<KeyValuePair<string, string>> Kept { get; } = new();

    public bool CanKeep { get; set; } = true;

    public ISaveDataLog Log => FakeLog;

    public string KeepUnreadable(
        string entryId,
        string data
    )
    {
        if (!CanKeep)
        {
            return null;
        }

        Kept.Add(new KeyValuePair<string, string>(
            entryId,
            data
        ));
        return "kept/" + entryId;
    }

    public void Register(IOpenEntry entry)
    {
        Registered.Add(entry);
    }

    public void Unregister(IOpenEntry entry)
    {
        Registered.Remove(entry);
    }

    public IOpenEntry Entry(string id)
    {
        return Registered.Single(entry => entry.Id == id);
    }
}

internal sealed class FakeLog : ISaveDataLog
{
    public List<string> Infos { get; } = new();

    public List<string> Warnings { get; } = new();

    public List<string> Errors { get; } = new();

    public List<string> Details { get; } = new();

    public void Info(string message)
    {
        Infos.Add(message);
    }

    public void Warning(string message)
    {
        Warnings.Add(message);
    }

    public void Error(string message)
    {
        Errors.Add(message);
    }

    public void Detail(string message)
    {
        Details.Add(message);
    }
}
