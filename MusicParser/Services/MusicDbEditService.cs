using ICSharpCode.SharpZipLib.Zip.Compression;
using ICSharpCode.SharpZipLib.Zip.Compression.Streams;
using Microsoft.Extensions.Logging;
using MusicParser.Crypto;

namespace MusicParser.Services;

public class MusicDbEditService : IMusicDbEditService
{
    private readonly ILogger<MusicDbEditService> _logger;

    public MusicDbEditService(ILogger<MusicDbEditService> logger)
    {
        _logger = logger;
    }

    public MusicDbPathRewriteResult RewriteTrackFilePathPrefix(
        string libraryPath,
        string fromPrefix,
        string toPrefix,
        bool applyChanges,
        bool createBackup)
    {
        if (string.IsNullOrWhiteSpace(libraryPath))
        {
            throw new ArgumentException("Le chemin de la librairie est requis.", nameof(libraryPath));
        }

        if (!File.Exists(libraryPath))
        {
            throw new FileNotFoundException($"Le fichier '{libraryPath}' n'existe pas.", libraryPath);
        }

        if (string.IsNullOrWhiteSpace(fromPrefix) || string.IsNullOrWhiteSpace(toPrefix))
        {
            throw new ArgumentException("Les préfixes source et cible sont requis.");
        }

        var normalizedFrom = NormalizePrefix(fromPrefix);
        var normalizedTo = NormalizePrefix(toPrefix);

        var container = MusicDbDecryptor.ReadContainerAndPayload(libraryPath);
        var (rewrittenPayload, result) = MusicDbPayloadPathRewriter.RewriteFileUrlEntries(
            container.PayloadBytes,
            oldPath => TryRewritePathPrefix(oldPath, normalizedFrom, normalizedTo));
        _logger.LogInformation(
            "Réécriture de chemins: examinés={Examined}, matchés={Matched}, réécrits={Rewritten}, trop longs={TooLong}",
            result.ExaminedUrlEntries,
            result.MatchedPrefixEntries,
            result.RewrittenEntries,
            result.SkippedBecauseTargetTooLong);

        if (!applyChanges || result.RewrittenEntries == 0)
        {
            result.Applied = false;
            return result;
        }

        var compressedPayload = Compress(rewrittenPayload);
        var rebuiltFile = MusicDbDecryptor.BuildEncryptedFile(
            container.HeaderBytes,
            compressedPayload,
            container.MaxCryptSize);

        var backupPath = createBackup ? CreateBackup(libraryPath) : null;
        WriteAtomically(libraryPath, rebuiltFile);
        _logger.LogInformation("Library.musicdb réécrit avec succès: {LibraryPath}", libraryPath);

        result.Applied = true;
        result.BackupPath = backupPath;
        return result;
    }

    private static byte[] Compress(byte[] payloadBytes)
    {
        using var outputStream = new MemoryStream();
        using (var zlibStream = new DeflaterOutputStream(outputStream, new Deflater(1)))
        {
            zlibStream.Write(payloadBytes, 0, payloadBytes.Length);
            zlibStream.Finish();
        }

        return outputStream.ToArray();
    }

    private static string? TryRewritePathPrefix(string oldPath, string fromPrefix, string toPrefix)
    {
        if (!oldPath.StartsWith(fromPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var suffix = oldPath[fromPrefix.Length..];
        return toPrefix + suffix;
    }

    private static string NormalizePrefix(string value)
    {
        var normalized = value.Replace('\\', '/').Trim();
        if (!normalized.StartsWith('/'))
        {
            normalized = "/" + normalized;
        }

        return normalized.EndsWith('/') ? normalized : normalized + "/";
    }

    private static string CreateBackup(string filePath)
    {
        var backupPath = filePath + $".musicparser.bak.{DateTime.Now:yyyyMMdd-HHmmss}";
        File.Copy(filePath, backupPath, overwrite: false);
        return backupPath;
    }

    private static void WriteAtomically(string destinationPath, byte[] bytes)
    {
        var tempPath = destinationPath + $".tmp-{Guid.NewGuid():N}";
        try
        {
            File.WriteAllBytes(tempPath, bytes);
            File.Move(tempPath, destinationPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }
}
