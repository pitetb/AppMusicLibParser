using Microsoft.Extensions.Logging.Abstractions;
using MusicParser.Export;
using MusicParser.App.Infrastructure;
using Microsoft.Data.Sqlite;
using MusicParser.Services;

namespace MusicParser.Tests;

public class ParserRegressionTests
{
    [Fact]
    public void DefaultLibraryPath_ShouldPointToAnExistingSample()
    {
        var path = LibraryPathResolver.GetDefaultLibraryPath();
        Assert.True(File.Exists(path), $"Default sample path should exist, got: {path}");
    }

    [Fact]
    public void ParseLibrary_ShouldPopulatePersistentIds_ForCoreEntities()
    {
        if (!TryConfigureAesKeyFromDotEnv())
        {
            return;
        }

        var service = new MusicLibraryService(NullLogger<MusicLibraryService>.Instance);
        var library = service.ParseLibrary(LibraryPathResolver.GetDefaultLibraryPath());

        Assert.NotEmpty(library.Tracks);
        Assert.NotEmpty(library.Albums);
        Assert.NotEmpty(library.Artists);
        Assert.NotEmpty(library.Playlists);

        Assert.All(library.Tracks, t => Assert.False(string.IsNullOrWhiteSpace(t.PersistentId)));
        Assert.All(library.Albums, a => Assert.False(string.IsNullOrWhiteSpace(a.PersistentId)));
        Assert.All(library.Artists, a => Assert.False(string.IsNullOrWhiteSpace(a.PersistentId)));
        Assert.All(library.Playlists, p => Assert.False(string.IsNullOrWhiteSpace(p.PersistentId)));
    }

    [Fact]
    public void ParseLibrary_ShouldKeepPlaylistTrackReferences()
    {
        if (!TryConfigureAesKeyFromDotEnv())
        {
            return;
        }

        var service = new MusicLibraryService(NullLogger<MusicLibraryService>.Instance);
        var library = service.ParseLibrary(LibraryPathResolver.GetDefaultLibraryPath());

        Assert.Contains(library.Playlists, p => p.TrackIds.Count > 0);
    }

    [Fact]
    public void ParseLibrary_PlaylistTracks_ShouldContainNonZeroTrackIds()
    {
        if (!TryConfigureAesKeyFromDotEnv())
        {
            return;
        }

        var service = new MusicLibraryService(NullLogger<MusicLibraryService>.Instance);
        var library = service.ParseLibrary(LibraryPathResolver.GetDefaultLibraryPath());

        var playlistTrackIds = library.Playlists.SelectMany(p => p.TrackIds).ToList();

        Assert.NotEmpty(playlistTrackIds);
        Assert.All(playlistTrackIds, id => Assert.NotEqual<ulong>(0, id));
    }

    [Fact]
    public void ParseLibrary_Playlists_ShouldExposeConsistentDerivedFlags()
    {
        if (!TryConfigureAesKeyFromDotEnv())
        {
            return;
        }

        var service = new MusicLibraryService(NullLogger<MusicLibraryService>.Instance);
        var library = service.ParseLibrary(LibraryPathResolver.GetDefaultLibraryPath());

        Assert.All(
            library.Playlists.Where(p => p.Type == MusicParser.Models.PlaylistType.Folder),
            p => Assert.True(p.IsFolder));

        Assert.All(
            library.Playlists.Where(p => p.Type == MusicParser.Models.PlaylistType.System || p.DistinguishedKind != 0),
            p => Assert.True(p.IsSystemPlaylist));

        Assert.All(
            library.Playlists.Where(p => p.HasSmartCriteria),
            p => Assert.True(p.Type == MusicParser.Models.PlaylistType.Smart || p.Type == MusicParser.Models.PlaylistType.System));
    }

    [Fact]
    public void ParseLibrary_PlaylistTrackPersistentIds_ShouldMatchTrackIds()
    {
        if (!TryConfigureAesKeyFromDotEnv())
        {
            return;
        }

        var service = new MusicLibraryService(NullLogger<MusicLibraryService>.Instance);
        var library = service.ParseLibrary(LibraryPathResolver.GetDefaultLibraryPath());

        var playlistsWithTracks = library.Playlists.Where(p => p.TrackIds.Count > 0).ToList();
        Assert.NotEmpty(playlistsWithTracks);

        foreach (var playlist in playlistsWithTracks)
        {
            Assert.Equal(playlist.TrackIds.Count, playlist.TrackPersistentIds.Count);
            for (var i = 0; i < playlist.TrackIds.Count; i++)
            {
                Assert.Equal(playlist.TrackIds[i].ToString("X16"), playlist.TrackPersistentIds[i]);
            }
        }
    }

    [Fact]
    public void SqliteExport_ShouldPersistPlaylistTracks_WithTrackReferences()
    {
        if (!TryConfigureAesKeyFromDotEnv())
        {
            return;
        }

        var service = new MusicLibraryService(NullLogger<MusicLibraryService>.Instance);
        var library = service.ParseLibrary(LibraryPathResolver.GetDefaultLibraryPath());

        var outputDbPath = Path.Combine(Path.GetTempPath(), $"musicparser-tests-{Guid.NewGuid():N}.db");
        try
        {
            var exporter = new SqliteExporter(outputDbPath);
            exporter.Export(library);

            var knownTrackIds = library.Tracks
                .Select(t => t.PersistentId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var expectedRows = library.Playlists
                .SelectMany(p => p.TrackIds)
                .Where(id => id != 0 && knownTrackIds.Contains(id.ToString("X16")))
                .Count();

            using var connection = new SqliteConnection($"Data Source={outputDbPath}");
            connection.Open();

            using var countCmd = connection.CreateCommand();
            countCmd.CommandText = "SELECT COUNT(*) FROM playlist_tracks;";
            var playlistTracksCount = Convert.ToInt32(countCmd.ExecuteScalar());
            Assert.Equal(expectedRows, playlistTracksCount);

            using var orphanCmd = connection.CreateCommand();
            orphanCmd.CommandText = """
                SELECT COUNT(*)
                FROM playlist_tracks pt
                LEFT JOIN tracks t ON t.persistent_id = pt.track_persistent_id
                WHERE t.persistent_id IS NULL;
                """;
            var orphanCount = Convert.ToInt32(orphanCmd.ExecuteScalar());
            Assert.Equal(0, orphanCount);
        }
        finally
        {
            if (File.Exists(outputDbPath))
            {
                File.Delete(outputDbPath);
            }
        }
    }

    private static bool TryConfigureAesKeyFromDotEnv()
    {
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("MUSICDB_AES_KEY")))
        {
            return true;
        }

        var repoRoot = FindRepositoryRoot();
        if (repoRoot is null)
        {
            return false;
        }

        var envPath = Path.Combine(repoRoot, ".env");
        if (!File.Exists(envPath))
        {
            return false;
        }

        var keyLine = File.ReadLines(envPath)
            .Select(line => line.Trim())
            .FirstOrDefault(line => line.StartsWith("MUSICDB_AES_KEY=", StringComparison.Ordinal));

        if (string.IsNullOrWhiteSpace(keyLine))
        {
            return false;
        }

        var keyValue = keyLine.Substring("MUSICDB_AES_KEY=".Length).Trim();
        if (string.IsNullOrWhiteSpace(keyValue))
        {
            return false;
        }

        Environment.SetEnvironmentVariable("MUSICDB_AES_KEY", keyValue);
        return true;
    }

    private static string? FindRepositoryRoot()
    {
        var current = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (current is not null)
        {
            if (Directory.Exists(Path.Combine(current.FullName, "libraries-music-samples")))
            {
                return current.FullName;
            }
            current = current.Parent;
        }

        return null;
    }
}
