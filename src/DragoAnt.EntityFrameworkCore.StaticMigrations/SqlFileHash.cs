using System.Security.Cryptography;
using DragoAnt.Shared.Resources;

namespace DragoAnt.EntityFrameworkCore.StaticMigrations;

/// <summary>
/// The hash of a SQL file with LF line ends, because git writes CRLF on Windows and LF on Linux.
/// For a file with LF it is the hash that every version has stored.
/// </summary>
internal static class SqlFileHash
{
    public static byte[] Compute(ResFile file) => SHA256.HashData(WithLineEnds(ReadBytes(file), crLf: false));

    public static IEnumerable<byte[]> ComputeFormer(ResFile file)
    {
        var bytes = ReadBytes(file);
        yield return SHA256.HashData(bytes);
        yield return SHA256.HashData(WithLineEnds(bytes, crLf: true));
    }

    private static byte[] ReadBytes(ResFile file)
    {
        using var stream = file.ReadStream();
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    private static byte[] WithLineEnds(byte[] text, bool crLf)
    {
        var result = new List<byte>(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
            {
                continue;
            }
            if (crLf && text[i] == '\n')
            {
                result.Add((byte)'\r');
            }
            result.Add(text[i]);
        }
        return result.ToArray();
    }
}
