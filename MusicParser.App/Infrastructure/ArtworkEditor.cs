using System.Security.Cryptography;
using System.Text;
using MusicParser.Models;
using TagLib;
using File = System.IO.File;

namespace MusicParser.App.Infrastructure;

public sealed class ArtworkEditSummary
{
    public int CandidateTracks { get; set; }
    public int UniqueFiles { get; set; }
    public int ProcessedFiles { get; set; }
    public int SkippedFiles { get; set; }
    public int FailedFiles { get; set; }
    public List<string> Errors { get; } = new();
}

public static class ArtworkEditor
{
    public static ArtworkEditSummary MaterializeLibraryArtworkFiles(
        IEnumerable<MusicTrack> tracks,
        string targetBaseName,
        bool overwrite,
        bool dryRun)
    {
        var summary = new ArtworkEditSummary();
        var selectedTracks = ArtworkTrackSelector.ResolveTracksWithExistingLocalFiles(tracks)
            .Where(t => IsMp3FilePath(t.FilePath))
            .ToList();

        summary.CandidateTracks = selectedTracks.Count;

        var byDirectory = selectedTracks
            .Where(t => ArtworkTrackSelector.TryResolveFilePath(t.FilePath, out _))
            .GroupBy(t => Path.GetDirectoryName(ResolvePath(t.FilePath)) ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .Where(g => !string.IsNullOrWhiteSpace(g.Key))
            .ToList();

        summary.UniqueFiles = byDirectory.Count;

        foreach (var group in byDirectory)
        {
            try
            {
                var exported = false;
                foreach (var track in group)
                {
                    if (!ArtworkTrackSelector.TryResolveFilePath(track.FilePath, out var trackPath))
                    {
                        continue;
                    }

                    using var media = TagLib.File.Create(trackPath);
                    var picture = media.Tag.Pictures.FirstOrDefault();
                    if (picture is null || picture.Data is null || picture.Data.Count == 0)
                    {
                        continue;
                    }

                    var extension = MimeToExtension(picture.MimeType);
                    var targetPath = Path.Combine(group.Key, $"{targetBaseName}.{extension}");
                    if (File.Exists(targetPath) && !overwrite)
                    {
                        summary.SkippedFiles++;
                        exported = true;
                        break;
                    }

                    if (!dryRun)
                    {
                        File.WriteAllBytes(targetPath, picture.Data.Data);
                    }

                    summary.ProcessedFiles++;
                    exported = true;
                    break;
                }

                if (!exported)
                {
                    summary.SkippedFiles++;
                }
            }
            catch (Exception ex)
            {
                summary.FailedFiles++;
                summary.Errors.Add($"{group.Key}: {ex.Message}");
            }
        }

        return summary;
    }

    public static ArtworkEditSummary ExportArtworks(
        IEnumerable<MusicTrack> tracks,
        string outputDirectory,
        int maxExports)
    {
        Directory.CreateDirectory(outputDirectory);

        var summary = new ArtworkEditSummary();
        var selectedTracks = ArtworkTrackSelector.ResolveTracksWithExistingLocalFiles(tracks);
        summary.CandidateTracks = selectedTracks.Count;
        summary.UniqueFiles = selectedTracks.Count;

        foreach (var track in selectedTracks.Take(maxExports))
        {
            if (!ArtworkTrackSelector.TryResolveFilePath(track.FilePath, out var trackPath))
            {
                summary.SkippedFiles++;
                continue;
            }

            try
            {
                using var media = TagLib.File.Create(trackPath);
                var picture = media.Tag.Pictures.FirstOrDefault();
                if (picture is null || picture.Data is null || picture.Data.Count == 0)
                {
                    summary.SkippedFiles++;
                    continue;
                }

                var extension = MimeToExtension(picture.MimeType);
                var baseName = BuildSafeName(track);
                var hashSuffix = HashPath(trackPath);
                var outputPath = Path.Combine(outputDirectory, $"{baseName}_{hashSuffix}.{extension}");

                File.WriteAllBytes(outputPath, picture.Data.Data);
                summary.ProcessedFiles++;
            }
            catch (Exception ex)
            {
                summary.FailedFiles++;
                summary.Errors.Add($"{trackPath}: {ex.Message}");
            }
        }

        return summary;
    }

    public static ArtworkEditSummary SetArtwork(
        IEnumerable<MusicTrack> tracks,
        string artworkPath,
        bool dryRun)
    {
        var summary = new ArtworkEditSummary();
        var selectedTracks = ArtworkTrackSelector.ResolveTracksWithExistingLocalFiles(tracks);
        summary.CandidateTracks = selectedTracks.Count;
        summary.UniqueFiles = selectedTracks.Count;

        var artworkBytes = File.ReadAllBytes(artworkPath);
        var mimeType = Path.GetExtension(artworkPath).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };

        foreach (var track in selectedTracks)
        {
            if (!ArtworkTrackSelector.TryResolveFilePath(track.FilePath, out var trackPath))
            {
                summary.SkippedFiles++;
                continue;
            }

            try
            {
                if (!dryRun)
                {
                    EnsureBackup(trackPath);
                    using var media = TagLib.File.Create(trackPath);
                    var picture = new Picture(new ByteVector(artworkBytes))
                    {
                        Type = PictureType.FrontCover,
                        MimeType = mimeType,
                        Description = "Cover"
                    };
                    media.Tag.Pictures = new IPicture[] { picture };
                    media.Save();
                }
                summary.ProcessedFiles++;
            }
            catch (Exception ex)
            {
                summary.FailedFiles++;
                summary.Errors.Add($"{trackPath}: {ex.Message}");
            }
        }

        return summary;
    }

    public static ArtworkEditSummary RemoveArtwork(IEnumerable<MusicTrack> tracks, bool dryRun)
    {
        var summary = new ArtworkEditSummary();
        var selectedTracks = ArtworkTrackSelector.ResolveTracksWithExistingLocalFiles(tracks);
        summary.CandidateTracks = selectedTracks.Count;
        summary.UniqueFiles = selectedTracks.Count;

        foreach (var track in selectedTracks)
        {
            if (!ArtworkTrackSelector.TryResolveFilePath(track.FilePath, out var trackPath))
            {
                summary.SkippedFiles++;
                continue;
            }

            try
            {
                if (!dryRun)
                {
                    EnsureBackup(trackPath);
                    using var media = TagLib.File.Create(trackPath);
                    media.Tag.Pictures = Array.Empty<IPicture>();
                    media.Save();
                }
                summary.ProcessedFiles++;
            }
            catch (Exception ex)
            {
                summary.FailedFiles++;
                summary.Errors.Add($"{trackPath}: {ex.Message}");
            }
        }

        return summary;
    }

    private static void EnsureBackup(string trackPath)
    {
        var backupPath = $"{trackPath}.musicparser.bak";
        if (!File.Exists(backupPath))
        {
            File.Copy(trackPath, backupPath, overwrite: false);
        }
    }

    private static string BuildSafeName(MusicTrack track)
    {
        var title = string.IsNullOrWhiteSpace(track.Title) ? "unknown-title" : track.Title;
        var artist = string.IsNullOrWhiteSpace(track.Artist) ? "unknown-artist" : track.Artist;
        var id = string.IsNullOrWhiteSpace(track.PersistentId) ? track.TrackId.ToString("X16") : track.PersistentId;
        var combined = $"{artist} - {title} [{id}]";

        var invalidChars = Path.GetInvalidFileNameChars();
        var safeChars = combined.Select(c => invalidChars.Contains(c) ? '_' : c).ToArray();
        return new string(safeChars);
    }

    private static string HashPath(string path)
    {
        using var sha1 = SHA1.Create();
        var bytes = sha1.ComputeHash(Encoding.UTF8.GetBytes(path));
        return Convert.ToHexString(bytes[..4]).ToLowerInvariant();
    }

    private static string MimeToExtension(string? mimeType)
    {
        return mimeType?.ToLowerInvariant() switch
        {
            "image/png" => "png",
            "image/webp" => "webp",
            "image/gif" => "gif",
            _ => "jpg"
        };
    }

    public static bool IsMp3FilePath(string? filePath)
    {
        if (!ArtworkTrackSelector.TryResolveFilePath(filePath, out var resolvedPath))
        {
            return false;
        }

        return resolvedPath.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase);
    }

    private static string ResolvePath(string? filePath)
    {
        ArtworkTrackSelector.TryResolveFilePath(filePath, out var resolvedPath);
        return resolvedPath;
    }
}
