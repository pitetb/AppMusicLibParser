using System.Buffers.Binary;
using System.Text;

namespace MusicParser.Services;

public static class MusicDbPayloadPathRewriter
{
    private const uint BomaSubtypeFileUrl = 0x000B;

    public static MusicDbPathRewriteResult RewriteFileUrlEntries(
        byte[] payloadBytes,
        Func<string, string?> pathRewrite)
    {
        var result = new MusicDbPathRewriteResult();
        if (payloadBytes.Length < 8)
        {
            return result;
        }

        var offset = ResolvePayloadStartOffset(payloadBytes);
        while (offset <= payloadBytes.Length - 8)
        {
            var signature = Encoding.ASCII.GetString(payloadBytes, offset, 4);
            if (IsAllZero(signature))
            {
                break;
            }

            var sectionSize = ReadSectionSize(payloadBytes, offset, signature);
            if (sectionSize < 8 || offset + sectionSize > payloadBytes.Length)
            {
                break;
            }

            if (signature == "boma")
            {
                TryRewriteBomaFileUrl(payloadBytes, offset, sectionSize, pathRewrite, result);
            }

            offset += sectionSize;
        }

        return result;
    }

    private static int ResolvePayloadStartOffset(byte[] payloadBytes)
    {
        var signature = Encoding.ASCII.GetString(payloadBytes, 0, 4);
        if (signature != "hsma")
        {
            return 0;
        }

        var hsmaSize = BinaryPrimitives.ReadUInt32LittleEndian(payloadBytes.AsSpan(4, 4));
        if (hsmaSize < 8 || hsmaSize > payloadBytes.Length)
        {
            return 0;
        }

        return (int)hsmaSize;
    }

    private static int ReadSectionSize(byte[] payloadBytes, int offset, string signature)
    {
        if (signature == "boma")
        {
            return (int)BinaryPrimitives.ReadUInt32LittleEndian(payloadBytes.AsSpan(offset + 8, 4));
        }

        return (int)BinaryPrimitives.ReadUInt32LittleEndian(payloadBytes.AsSpan(offset + 4, 4));
    }

    private static void TryRewriteBomaFileUrl(
        byte[] payloadBytes,
        int sectionOffset,
        int sectionSize,
        Func<string, string?> pathRewrite,
        MusicDbPathRewriteResult result)
    {
        if (sectionSize < 36)
        {
            return;
        }

        var subType = BinaryPrimitives.ReadUInt32LittleEndian(payloadBytes.AsSpan(sectionOffset + 12, 4));
        if (subType != BomaSubtypeFileUrl)
        {
            return;
        }

        var dataOffset = sectionOffset + 16;
        var dataLength = sectionSize - 16;
        if (dataLength < 20)
        {
            return;
        }

        var urlLength = (int)BinaryPrimitives.ReadUInt32LittleEndian(payloadBytes.AsSpan(dataOffset + 8, 4));
        if (urlLength <= 0 || urlLength > dataLength - 20)
        {
            return;
        }

        var urlBytesOffset = dataOffset + 20;
        var urlBytes = payloadBytes.AsSpan(urlBytesOffset, urlLength).ToArray();
        var storedUrl = Encoding.UTF8.GetString(urlBytes);
        var decodedPath = DecodeFileUrl(storedUrl);
        if (decodedPath is null)
        {
            return;
        }

        result.ExaminedUrlEntries++;
        var rewrittenPath = pathRewrite(decodedPath);
        if (string.IsNullOrWhiteSpace(rewrittenPath) || string.Equals(decodedPath, rewrittenPath, StringComparison.Ordinal))
        {
            return;
        }

        result.MatchedPrefixEntries++;
        var rewrittenUrl = BuildFileUrl(rewrittenPath);
        var rewrittenUrlBytes = Encoding.UTF8.GetBytes(rewrittenUrl);
        if (rewrittenUrlBytes.Length > urlLength)
        {
            result.SkippedBecauseTargetTooLong++;
            return;
        }

        rewrittenUrlBytes.CopyTo(payloadBytes.AsSpan(urlBytesOffset, rewrittenUrlBytes.Length));
        if (rewrittenUrlBytes.Length < urlLength)
        {
            payloadBytes.AsSpan(urlBytesOffset + rewrittenUrlBytes.Length, urlLength - rewrittenUrlBytes.Length).Clear();
        }

        BinaryPrimitives.WriteUInt32LittleEndian(payloadBytes.AsSpan(dataOffset + 8, 4), (uint)rewrittenUrlBytes.Length);

        result.RewrittenEntries++;
        result.Changes.Add(new MusicDbPathRewriteChange
        {
            OldPath = decodedPath,
            NewPath = rewrittenPath
        });
    }

    private static string? DecodeFileUrl(string value)
    {
        try
        {
            var decoded = Uri.UnescapeDataString(value);
            if (!decoded.StartsWith("file:///", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return "/" + decoded[8..];
        }
        catch
        {
            return null;
        }
    }

    private static string BuildFileUrl(string path)
    {
        var absolutePath = path.StartsWith("/") ? path : "/" + path;
        var uriBuilder = new UriBuilder
        {
            Scheme = "file",
            Host = string.Empty,
            Path = absolutePath
        };
        return uriBuilder.Uri.AbsoluteUri;
    }

    private static bool IsAllZero(string signature)
    {
        foreach (var c in signature)
        {
            if (c != '\0')
            {
                return false;
            }
        }

        return true;
    }
}
