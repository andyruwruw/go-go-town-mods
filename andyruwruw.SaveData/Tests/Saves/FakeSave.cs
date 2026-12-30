using System;
using System.IO;
using System.Text;

namespace GoGoTownMods.Tests.SaveData;

/// <summary>
/// Builds byte arrays in the game's .sav layout the way SaveDataPC.SaveAsync writes them, for tests
/// that must not depend on real game files: magic, version, meta, [release + build], icon, body, magic.
/// </summary>
internal static class FakeSave
{
    public static byte[] Build(
        int bodySize = 64,
        int version = 109,
        string meta = "{\"Date\":1,\"Day\":17}",
        string build = "1.0.26909"
    )
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(
            stream,
            Encoding.UTF8
        );
        writer.Write("GGT");
        writer.Write(version);
        byte[] json = Encoding.UTF8.GetBytes(meta);
        writer.Write(json.Length);
        writer.Write(json);
        if (version >= 23)
        {
            writer.Write(0);
            writer.Write(build);
        }

        byte[] png = Filled(
            40,
            0x89
        );
        writer.Write(png.Length);
        writer.Write(png);
        byte[] body = Filled(
            bodySize,
            0x22
        );
        writer.Write(body.Length);
        writer.Write(body);
        writer.Write("GGT");
        return stream.ToArray();
    }

    public static byte[] WithTail(
        byte[] save,
        int tailSize
    )
    {
        var result = new byte[save.Length + tailSize];
        save.CopyTo(
            result,
            0
        );
        Filled(
            tailSize,
            0x5A
        ).CopyTo(
            result,
            save.Length
        );
        return result;
    }

    public static byte[] OverwriteInPlace(
        byte[] existing,
        byte[] newer
    )
    {
        var result = (byte[])existing.Clone();
        if (newer.Length > result.Length)
        {
            result = new byte[newer.Length];
        }

        newer.CopyTo(
            result,
            0
        );
        return result;
    }

    public static string WriteTemp(
        string root,
        byte[] bytes,
        string name = "DWC_Save_0.sav"
    )
    {
        Directory.CreateDirectory(root);
        string path = Path.Combine(
            root,
            name
        );
        File.WriteAllBytes(
            path,
            bytes
        );
        return path;
    }

    private static byte[] Filled(
        int size,
        byte value
    )
    {
        var bytes = new byte[size];
        Array.Fill(
            bytes,
            value
        );
        return bytes;
    }
}
