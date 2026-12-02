using MusicParser.Models;

namespace MusicParser.App.Infrastructure;

public sealed class ArtworkSelectionCriteria
{
    public string? Query { get; init; }
    public string? Artist { get; init; }
    public string? Album { get; init; }
    public string? PersistentId { get; init; }
}

public static class ArtworkTrackSelector
{
    public static bool HasAnyFilter(ArtworkSelectionCriteria criteria)
    {
        return !string.IsNullOrWhiteSpace(criteria.Query)
            || !string.IsNullOrWhiteSpace(criteria.Artist)
            || !string.IsNullOrWhiteSpace(criteria.Album)
            || !string.IsNullOrWhiteSpace(criteria.PersistentId);
    }

    public static List<MusicTrack> FilterTracks(IEnumerable<MusicTrack> tracks, ArtworkSelectionCriteria criteria)
    {
        return tracks.Where(track =>
            Matches(track.PersistentId, criteria.PersistentId)
            && MatchesAny(track, criteria.Query)
            && Matches(track.Artist, criteria.Artist)
            && Matches(track.Album, criteria.Album))
            .ToList();
    }

    public static List<MusicTrack> ResolveTracksWithExistingLocalFiles(IEnumerable<MusicTrack> tracks)
    {
        return tracks
            .Where(t => TryResolveFilePath(t.FilePath, out _))
            .GroupBy(t => ResolveFilePathOrEmpty(t.FilePath), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();
    }

    public static bool TryResolveFilePath(string? filePath, out string resolvedPath)
    {
        resolvedPath = ResolveFilePathOrEmpty(filePath);
        return !string.IsNullOrEmpty(resolvedPath) && File.Exists(resolvedPath);
    }

    private static string ResolveFilePathOrEmpty(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return string.Empty;
        }

        var path = filePath.Trim();
        if (path.StartsWith("file://", StringComparison.OrdinalIgnoreCase)
            && Uri.TryCreate(path, UriKind.Absolute, out var uri)
            && uri.IsFile)
        {
            path = uri.LocalPath;
        }

        path = path.Replace('\\', Path.DirectorySeparatorChar);
        return Path.IsPathRooted(path) ? path : string.Empty;
    }

    private static bool MatchesAny(MusicTrack track, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        return Contains(track.Title, query)
            || Contains(track.Artist, query)
            || Contains(track.Album, query)
            || Contains(track.PersistentId, query);
    }

    private static bool Matches(string? value, string? expected)
    {
        return string.IsNullOrWhiteSpace(expected) || Contains(value, expected);
    }

    private static bool Contains(string? value, string expected)
    {
        return value?.Contains(expected, StringComparison.OrdinalIgnoreCase) ?? false;
    }
}
