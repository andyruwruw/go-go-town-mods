using GoGoTownMods.SaveData.Core;
using Xunit;

namespace GoGoTownMods.Tests.SaveData;

public class EntriesJsonConverterTests
{
    [Fact]
    public void OldBlocks_ReadTypedAndPlainEntries()
    {
        var block = new ModDataBlock { HeaderHash = "h" };
        block.Entries["typed.mod"] = "{\"SaveDataEntry\":1,\"Version\":1,\"Value\":{\"Count\":3}}";
        block.Entries["raw.mod"] = "x";

        ModDataBlock read = ModDataBlock.FromJsonBytes(block.ToJsonBytes());

        Assert.Equal(
            "x",
            read.Entries["raw.mod"]
        );
        Assert.StartsWith(
            "{\"SaveDataEntry\":1",
            read.Entries["typed.mod"]
        );
    }
}
