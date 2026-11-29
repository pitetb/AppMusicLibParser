using System.Text.Json;
using System.Text.Json.Serialization;
using MusicParser.Models;

namespace MusicParser.Export;

/// <summary>
/// Exporte la bibliothèque MusicDB vers un fichier JSON
/// </summary>
public class JsonExporter
{
    private readonly string _outputPath;
    private readonly JsonSerializerOptions _jsonOptions;

    public JsonExporter(string outputPath)
    {
        _outputPath = outputPath ?? throw new ArgumentNullException(nameof(outputPath));
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter() }
        };
    }

    public void Export(MusicLibrary library)
    {
        try
        {
            // Debug: Check for nulls
            Console.WriteLine($"DEBUG: Checking data...");
            foreach (var track in library.Tracks.Take(3))
            {
                Console.WriteLine($"  Track: Title={track.Title}, Artist={track.Artist}, Album={track.Album}");
            }
            foreach (var album in library.Albums.Take(3))
            {
                Console.WriteLine($"  Album: Title={album.Title}, Artist={album.Artist}");
            }
            foreach (var artist in library.Artists.Take(3))
            {
                Console.WriteLine($"  Artist: Name={artist.Name}");
            }
            
            var exportData = new
            {
                metadata = new
                {
                    exportedAt = DateTime.UtcNow,
                    libraryPath = library.LibraryPath,
                    parsedAt = library.ParsedAt,
                    statistics = new
                    {
                        totalTracks = library.Tracks.Count,
                        totalAlbums = library.Albums.Count,
                        totalArtists = library.Artists.Count,
                        totalPlaylists = library.Playlists.Count,
                        totalPlayCount = library.Tracks.Sum(t => (long)t.PlayCount),
                        averagePlayCount = library.Tracks.Any() 
                            ? library.Tracks.Where(t => t.PlayCount > 0).Average(t => t.PlayCount) 
                            : 0.0,
                        tracksWithRating = library.Tracks.Count(t => t.Rating > 0),
                        tracksWithPlayCount = library.Tracks.Count(t => t.PlayCount > 0),
                    }
                },
                tracks = library.Tracks.OrderBy(t => t.Artist ?? "").ThenBy(t => t.Album ?? "").ThenBy(t => t.Title ?? "").ToList(),
                albums = library.Albums.OrderBy(a => a.Artist ?? a.AlbumArtist ?? "").ThenBy(a => a.Title ?? "").ToList(),
                artists = library.Artists.OrderBy(a => a.Name ?? "").ToList(),
                playlists = library.Playlists.OrderBy(p => p.Name ?? "").ToList(),
            };

            var json = JsonSerializer.Serialize(exportData, _jsonOptions);
            File.WriteAllText(_outputPath, json);

            Console.WriteLine($"✅ Exported to: {_outputPath}");
            Console.WriteLine($"   File size: {new FileInfo(_outputPath).Length:N0} bytes");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DEBUG: Export error - {ex.Message}");
            Console.WriteLine($"DEBUG: Tracks: {library.Tracks.Count}, Albums: {library.Albums.Count}");
            Console.WriteLine($"DEBUG: Stack: {ex.StackTrace}");
            throw;
        }
    }

    public void ExportCompact(MusicLibrary library)
    {
        var compactTracks = library.Tracks.Select(t => new
        {
            t.PersistentId,
            t.Title,
            t.Artist,
            t.Album,
            t.Duration,
            t.Rating,
            t.LikeStatus,
            t.PlayCount,
            t.Year
        }).OrderBy(t => t.Artist).ThenBy(t => t.Album).ThenBy(t => t.Title);

        var compactAlbums = library.Albums.Select(a => new
        {
            a.PersistentId,
            a.Title,
            a.Artist,
            a.TrackCount,
            a.Rating
        }).OrderBy(a => a.Artist).ThenBy(a => a.Title);

        var compactArtists = library.Artists.Select(a => new
        {
            a.PersistentId,
            a.Name,
            a.AlbumCount,
            a.TrackCount,
            a.Rating
        }).OrderBy(a => a.Name);

        var compactPlaylists = library.Playlists.Select(p => new
        {
            p.PersistentId,
            p.Name,
            p.Type,
            p.TrackCount,
            p.PlayCount
        }).OrderBy(p => p.Name);

        var exportData = new
        {
            exported = DateTime.UtcNow,
            stats = new
            {
                tracks = library.Tracks.Count,
                albums = library.Albums.Count,
                artists = library.Artists.Count,
                playlists = library.Playlists.Count
            },
            tracks = compactTracks,
            albums = compactAlbums,
            artists = compactArtists,
            playlists = compactPlaylists
        };

        var json = JsonSerializer.Serialize(exportData, _jsonOptions);
        File.WriteAllText(_outputPath, json);

        Console.WriteLine($"✅ Compact export to: {_outputPath}");
        Console.WriteLine($"   File size: {new FileInfo(_outputPath).Length:N0} bytes");
    }
}
