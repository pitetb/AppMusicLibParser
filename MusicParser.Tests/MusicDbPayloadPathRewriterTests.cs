using System.Buffers.Binary;
using System.Text;
using MusicParser.Services;

namespace MusicParser.Tests;

public class MusicDbPayloadPathRewriterTests
{
    [Fact]
    public void RewriteFileUrlEntries_ShouldRewriteWhenReplacementFits()
    {
        var oldPath = "/Users/ben/Music/Music/Music/Artist/Album/Track.mp3";
        var payload = BuildSingleBomaFileUrlPayload(BuildFileUrl(oldPath));

        var (rewrittenPayload, result) = MusicDbPayloadPathRewriter.RewriteFileUrlEntries(
            payload,
            path => path.Replace("/Music/Music/Music/", "/Music/Music/", StringComparison.Ordinal));

        Assert.Equal(1, result.ExaminedUrlEntries);
        Assert.Equal(1, result.MatchedPrefixEntries);
        Assert.Equal(1, result.RewrittenEntries);
        Assert.Equal(0, result.SkippedBecauseTargetTooLong);
        Assert.Single(result.Changes);
        Assert.Equal("/Users/ben/Music/Music/Artist/Album/Track.mp3", result.Changes[0].NewPath);
        Assert.True(rewrittenPayload.Length < payload.Length);
    }

    [Fact]
    public void RewriteFileUrlEntries_ShouldRewriteWhenReplacementIsLonger()
    {
        var oldPath = "/Users/ben/Music/Artist/Track.mp3";
        var payload = BuildSingleBomaFileUrlPayload(BuildFileUrl(oldPath));
        var newPath = "/Users/ben/Music/this/path/is/definitely/longer/than/the/original/track/location/Track.mp3";

        var (rewrittenPayload, result) = MusicDbPayloadPathRewriter.RewriteFileUrlEntries(
            payload,
            _ => newPath);

        Assert.Equal(1, result.ExaminedUrlEntries);
        Assert.Equal(1, result.MatchedPrefixEntries);
        Assert.Equal(1, result.RewrittenEntries);
        Assert.Equal(0, result.SkippedBecauseTargetTooLong);
        Assert.Single(result.Changes);
        Assert.Equal(newPath, result.Changes[0].NewPath);
        Assert.True(rewrittenPayload.Length > payload.Length);

        var rewrittenSectionSize = (int)BinaryPrimitives.ReadUInt32LittleEndian(rewrittenPayload.AsSpan(8, 4));
        Assert.Equal(rewrittenPayload.Length, rewrittenSectionSize);
    }

    private static byte[] BuildSingleBomaFileUrlPayload(string storedUrl)
    {
        var urlBytes = Encoding.UTF8.GetBytes(storedUrl);
        var bomaDataLength = 20 + urlBytes.Length;
        var sectionLength = 16 + bomaDataLength;

        var payload = new byte[sectionLength];
        Encoding.ASCII.GetBytes("boma").CopyTo(payload, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(4, 4), 0x14);
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(8, 4), (uint)sectionLength);
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(12, 4), 0x000B);

        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(16, 4), 0);
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(20, 4), 2);
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(24, 4), (uint)urlBytes.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(28, 4), 0);
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(32, 4), 0);
        urlBytes.CopyTo(payload.AsSpan(36, urlBytes.Length));

        return payload;
    }

    private static string BuildFileUrl(string absolutePath)
    {
        var uriBuilder = new UriBuilder
        {
            Scheme = "file",
            Host = string.Empty,
            Path = absolutePath
        };
        return uriBuilder.Uri.AbsoluteUri;
    }
}
