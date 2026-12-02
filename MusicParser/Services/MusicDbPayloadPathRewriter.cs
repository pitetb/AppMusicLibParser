using System.Buffers.Binary;
using System.Text;

namespace MusicParser.Services;

public static class MusicDbPayloadPathRewriter
{
    private const uint BomaSubtypeFileUrl = 0x000B;

    public static (byte[] RewrittenPayload, MusicDbPathRewriteResult Result) RewriteFileUrlEntries(
        byte[] originalPayloadBytes,
        Func<string, string?> pathRewrite)
    {
        var result = new MusicDbPathRewriteResult();
        if (originalPayloadBytes.Length < 8)
        {
            return (originalPayloadBytes.ToArray(), result);
        }

        using var output = new MemoryStream(originalPayloadBytes.Length + 1024);
        var offset = ResolvePayloadStartOffset(originalPayloadBytes);

        if (offset > 0)
        {
            output.Write(originalPayloadBytes, 0, offset);
        }

        while (offset <= originalPayloadBytes.Length - 8)
        {
            var signature = Encoding.ASCII.GetString(originalPayloadBytes, offset, 4);
            if (IsAllZero(signature))
            {
                output.Write(originalPayloadBytes, offset, originalPayloadBytes.Length - offset);
                break;
            }

            var sectionSize = ReadSectionSize(originalPayloadBytes, offset, signature);
            if (sectionSize < 8 || offset + sectionSize > originalPayloadBytes.Length)
            {
                output.Write(originalPayloadBytes, offset, originalPayloadBytes.Length - offset);
                break;
            }

            if (signature == "boma")
            {
                var rewrittenSection = RewriteBomaFileUrlSection(originalPayloadBytes, offset, sectionSize, pathRewrite, result);
                output.Write(rewrittenSection, 0, rewrittenSection.Length);
            }
            else
            {
                output.Write(originalPayloadBytes, offset, sectionSize);
            }

            offset += sectionSize;
        }

        if (offset < originalPayloadBytes.Length)
        {
            output.Write(originalPayloadBytes, offset, originalPayloadBytes.Length - offset);
        }

        return (output.ToArray(), result);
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

    private static byte[] RewriteBomaFileUrlSection(
        byte[] payloadBytes,
        int sectionOffset,
        int sectionSize,
        Func<string, string?> pathRewrite,
        MusicDbPathRewriteResult result)
    {
        if (sectionSize < 36)
        {
            return payloadBytes.AsSpan(sectionOffset, sectionSize).ToArray();
        }

        var subType = BinaryPrimitives.ReadUInt32LittleEndian(payloadBytes.AsSpan(sectionOffset + 12, 4));
        if (subType != BomaSubtypeFileUrl)
        {
            return payloadBytes.AsSpan(sectionOffset, sectionSize).ToArray();
        }

        var dataOffset = sectionOffset + 16;
        var dataLength = sectionSize - 16;
        if (dataLength < 20)
        {
            return payloadBytes.AsSpan(sectionOffset, sectionSize).ToArray();
        }

        var urlLength = (int)BinaryPrimitives.ReadUInt32LittleEndian(payloadBytes.AsSpan(dataOffset + 8, 4));
        if (urlLength <= 0 || urlLength > dataLength - 20)
        {
            return payloadBytes.AsSpan(sectionOffset, sectionSize).ToArray();
        }

        var urlBytesOffset = dataOffset + 20;
        var urlBytes = payloadBytes.AsSpan(urlBytesOffset, urlLength).ToArray();
        var storedUrl = Encoding.UTF8.GetString(urlBytes);
        var decodedPath = DecodeFileUrl(storedUrl);
        if (decodedPath is null)
        {
            return payloadBytes.AsSpan(sectionOffset, sectionSize).ToArray();
        }

        result.ExaminedUrlEntries++;
        var rewrittenPath = pathRewrite(decodedPath);
        if (string.IsNullOrWhiteSpace(rewrittenPath) || string.Equals(decodedPath, rewrittenPath, StringComparison.Ordinal))
        {
            return payloadBytes.AsSpan(sectionOffset, sectionSize).ToArray();
        }

        result.MatchedPrefixEntries++;
        var rewrittenUrl = BuildFileUrl(rewrittenPath);
        var rewrittenUrlBytes = Encoding.UTF8.GetBytes(rewrittenUrl);

        var oldHeaderAndData = payloadBytes.AsSpan(sectionOffset + 16, 20).ToArray();
        var oldTailOffset = urlBytesOffset + urlLength;
        var oldTailLength = sectionOffset + sectionSize - oldTailOffset;
        var oldTail = payloadBytes.AsSpan(oldTailOffset, oldTailLength).ToArray();

        var newSectionSize = sectionSize - urlLength + rewrittenUrlBytes.Length;
        var rewrittenSection = new byte[newSectionSize];
        payloadBytes.AsSpan(sectionOffset, 16).CopyTo(rewrittenSection);
        oldHeaderAndData.CopyTo(rewrittenSection, 16);
        rewrittenUrlBytes.CopyTo(rewrittenSection, 36);
        oldTail.CopyTo(rewrittenSection, 36 + rewrittenUrlBytes.Length);

        BinaryPrimitives.WriteUInt32LittleEndian(rewrittenSection.AsSpan(8, 4), (uint)newSectionSize);
        BinaryPrimitives.WriteUInt32LittleEndian(rewrittenSection.AsSpan(24, 4), (uint)rewrittenUrlBytes.Length);

        result.RewrittenEntries++;
        result.Changes.Add(new MusicDbPathRewriteChange
        {
            OldPath = decodedPath,
            NewPath = rewrittenPath
        });

        return rewrittenSection;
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
