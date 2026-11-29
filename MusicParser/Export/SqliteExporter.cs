using Microsoft.Data.Sqlite;
using MusicParser.Models;

namespace MusicParser.Export;

/// <summary>
/// Exporte la bibliothèque MusicDB vers une base SQLite
/// </summary>
public class SqliteExporter
{
    private readonly string _outputPath;

    public SqliteExporter(string outputPath)
    {
        _outputPath = outputPath ?? throw new ArgumentNullException(nameof(outputPath));
    }

    public void Export(MusicLibrary library)
    {
        using var connection = new SqliteConnection($"Data Source={_outputPath}");
        connection.Open();

        CreateSchema(connection);
        InsertData(connection, library);

        Console.WriteLine($"✅ Exported to: {_outputPath}");
        Console.WriteLine($"   Tracks: {library.Tracks.Count:N0}");
        Console.WriteLine($"   Albums: {library.Albums.Count:N0}");
        Console.WriteLine($"   Artists: {library.Artists.Count:N0}");
        Console.WriteLine($"   Playlists: {library.Playlists.Count:N0}");
    }

    private void CreateSchema(SqliteConnection connection)
    {
        var commands = new[]
        {
            @"
            CREATE TABLE IF NOT EXISTS tracks (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                persistent_id TEXT UNIQUE,
                title TEXT,
                artist TEXT,
                album TEXT,
                album_persistent_id TEXT,
                artist_persistent_id TEXT,
                duration INT,
                bitrate INT,
                sample_rate INT,
                track_number INT,
                disc_number INT,
                year INT,
                genre TEXT,
                rating INT,
                like_status INT,
                play_count INT,
                skip_count INT,
                last_played_utc DATETIME,
                date_added_utc DATETIME,
                file_path TEXT,
                is_valid INT,
                created_at DATETIME DEFAULT CURRENT_TIMESTAMP
            );
            ",
            @"
            CREATE TABLE IF NOT EXISTS albums (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                persistent_id TEXT UNIQUE,
                title TEXT,
                artist TEXT,
                album_artist TEXT,
                track_count INT,
                rating INT,
                release_date DATETIME,
                sort_title TEXT,
                is_valid INT,
                created_at DATETIME DEFAULT CURRENT_TIMESTAMP
            );
            ",
            @"
            CREATE TABLE IF NOT EXISTS artists (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                persistent_id TEXT UNIQUE,
                name TEXT,
                album_count INT,
                track_count INT,
                rating INT,
                is_valid INT,
                created_at DATETIME DEFAULT CURRENT_TIMESTAMP
            );
            ",
            @"
            CREATE TABLE IF NOT EXISTS playlists (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                persistent_id TEXT UNIQUE,
                name TEXT,
                type TEXT,
                track_count INT,
                play_count INT,
                is_smart INT,
                is_folder INT,
                is_system INT,
                created_utc DATETIME,
                modified_utc DATETIME,
                parent_persistent_id TEXT,
                cloud_status INT,
                share_mode INT,
                is_valid INT,
                created_at DATETIME DEFAULT CURRENT_TIMESTAMP
            );
            ",
            @"
            CREATE TABLE IF NOT EXISTS playlist_tracks (
                playlist_persistent_id TEXT,
                track_persistent_id TEXT,
                position INT,
                PRIMARY KEY (playlist_persistent_id, track_persistent_id),
                FOREIGN KEY (playlist_persistent_id) REFERENCES playlists(persistent_id),
                FOREIGN KEY (track_persistent_id) REFERENCES tracks(persistent_id)
            );
            ",
            @"
            CREATE TABLE IF NOT EXISTS library_metadata (
                key TEXT PRIMARY KEY,
                value TEXT,
                created_at DATETIME DEFAULT CURRENT_TIMESTAMP
            );
            ",
            // Create indexes for common queries
            "CREATE INDEX IF NOT EXISTS idx_tracks_artist ON tracks(artist);",
            "CREATE INDEX IF NOT EXISTS idx_tracks_album ON tracks(album);",
            "CREATE INDEX IF NOT EXISTS idx_tracks_rating ON tracks(rating);",
            "CREATE INDEX IF NOT EXISTS idx_tracks_play_count ON tracks(play_count DESC);",
            "CREATE INDEX IF NOT EXISTS idx_albums_artist ON albums(artist);",
            "CREATE INDEX IF NOT EXISTS idx_playlists_name ON playlists(name);",
        };

        foreach (var cmd in commands)
        {
            using var command = connection.CreateCommand();
            command.CommandText = cmd;
            command.ExecuteNonQuery();
        }
    }

    private void InsertData(SqliteConnection connection, MusicLibrary library)
    {
        // Insert tracks
        InsertTracks(connection, library.Tracks);

        // Insert albums
        InsertAlbums(connection, library.Albums);

        // Insert artists
        InsertArtists(connection, library.Artists);

        // Insert playlists
        InsertPlaylists(connection, library.Playlists);
        var knownTrackIds = library.Tracks
            .Select(t => t.PersistentId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        InsertPlaylistTracks(connection, library.Playlists, knownTrackIds);

        // Insert metadata
        InsertMetadata(connection, library);
    }

    private void InsertTracks(SqliteConnection connection, List<MusicTrack> tracks)
    {
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            INSERT OR REPLACE INTO tracks (
                persistent_id, title, artist, album, album_persistent_id, artist_persistent_id,
                duration, bitrate, sample_rate, track_number, disc_number, year, genre,
                rating, like_status, play_count, skip_count, last_played_utc, date_added_utc,
                file_path, is_valid
            ) VALUES (
                @persistent_id, @title, @artist, @album, @album_persistent_id, @artist_persistent_id,
                @duration, @bitrate, @sample_rate, @track_number, @disc_number, @year, @genre,
                @rating, @like_status, @play_count, @skip_count, @last_played_utc, @date_added_utc,
                @file_path, @is_valid
            );";

        var persistentIdParam = command.Parameters.Add("@persistent_id", SqliteType.Text);
        var titleParam = command.Parameters.Add("@title", SqliteType.Text);
        var artistParam = command.Parameters.Add("@artist", SqliteType.Text);
        var albumParam = command.Parameters.Add("@album", SqliteType.Text);
        var albumPersistentIdParam = command.Parameters.Add("@album_persistent_id", SqliteType.Text);
        var artistPersistentIdParam = command.Parameters.Add("@artist_persistent_id", SqliteType.Text);
        var durationParam = command.Parameters.Add("@duration", SqliteType.Integer);
        var bitrateParam = command.Parameters.Add("@bitrate", SqliteType.Integer);
        var sampleRateParam = command.Parameters.Add("@sample_rate", SqliteType.Integer);
        var trackNumberParam = command.Parameters.Add("@track_number", SqliteType.Integer);
        var discNumberParam = command.Parameters.Add("@disc_number", SqliteType.Integer);
        var yearParam = command.Parameters.Add("@year", SqliteType.Integer);
        var genreParam = command.Parameters.Add("@genre", SqliteType.Text);
        var ratingParam = command.Parameters.Add("@rating", SqliteType.Integer);
        var likeStatusParam = command.Parameters.Add("@like_status", SqliteType.Integer);
        var playCountParam = command.Parameters.Add("@play_count", SqliteType.Integer);
        var skipCountParam = command.Parameters.Add("@skip_count", SqliteType.Integer);
        var lastPlayedParam = command.Parameters.Add("@last_played_utc", SqliteType.Text);
        var dateAddedParam = command.Parameters.Add("@date_added_utc", SqliteType.Text);
        var filePathParam = command.Parameters.Add("@file_path", SqliteType.Text);
        var isValidParam = command.Parameters.Add("@is_valid", SqliteType.Integer);

        foreach (var track in tracks)
        {
            persistentIdParam.Value = track.PersistentId ?? $"unknown_{Guid.NewGuid():N}";
            titleParam.Value = track.Title ?? "";
            artistParam.Value = track.Artist ?? "";
            albumParam.Value = track.Album ?? "";
            albumPersistentIdParam.Value = track.AlbumPersistentId ?? "";
            artistPersistentIdParam.Value = track.ArtistPersistentId ?? "";
            durationParam.Value = track.Duration;
            bitrateParam.Value = track.Bitrate;
            sampleRateParam.Value = track.SampleRate;
            trackNumberParam.Value = track.TrackNumber;
            discNumberParam.Value = track.DiscNumber;
            yearParam.Value = track.Year;
            genreParam.Value = track.Genre ?? "";
            ratingParam.Value = track.Rating;
            likeStatusParam.Value = track.LikeStatus;
            playCountParam.Value = track.PlayCount;
            skipCountParam.Value = track.SkipCount;
            lastPlayedParam.Value = track.LastPlayedUtc?.ToString("O") ?? (object)DBNull.Value;
            dateAddedParam.Value = track.DateAddedUtc?.ToString("O") ?? (object)DBNull.Value;
            filePathParam.Value = track.FilePath ?? "";
            isValidParam.Value = track.IsValid ? 1 : 0;

            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    private void InsertAlbums(SqliteConnection connection, List<Album> albums)
    {
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            INSERT OR REPLACE INTO albums (
                persistent_id, title, artist, album_artist, track_count, rating,
                release_date, sort_title, is_valid
            ) VALUES (
                @persistent_id, @title, @artist, @album_artist, @track_count, @rating,
                @release_date, @sort_title, @is_valid
            );";

        var persistentIdParam = command.Parameters.Add("@persistent_id", SqliteType.Text);
        var titleParam = command.Parameters.Add("@title", SqliteType.Text);
        var artistParam = command.Parameters.Add("@artist", SqliteType.Text);
        var albumArtistParam = command.Parameters.Add("@album_artist", SqliteType.Text);
        var trackCountParam = command.Parameters.Add("@track_count", SqliteType.Integer);
        var ratingParam = command.Parameters.Add("@rating", SqliteType.Integer);
        var releaseDateParam = command.Parameters.Add("@release_date", SqliteType.Text);
        var sortTitleParam = command.Parameters.Add("@sort_title", SqliteType.Text);
        var isValidParam = command.Parameters.Add("@is_valid", SqliteType.Integer);

        foreach (var album in albums)
        {
            persistentIdParam.Value = album.PersistentId ?? $"unknown_{Guid.NewGuid():N}";
            titleParam.Value = album.Title ?? "";
            artistParam.Value = album.Artist ?? "";
            albumArtistParam.Value = album.AlbumArtist ?? "";
            trackCountParam.Value = album.TrackCount;
            ratingParam.Value = album.Rating;
            releaseDateParam.Value = album.ReleaseDateUtc?.ToString("O") ?? (object)DBNull.Value;
            sortTitleParam.Value = album.SortTitle ?? "";
            isValidParam.Value = album.IsValid ? 1 : 0;

            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    private void InsertArtists(SqliteConnection connection, List<Artist> artists)
    {
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            INSERT OR REPLACE INTO artists (
                persistent_id, name, album_count, track_count, rating, is_valid
            ) VALUES (
                @persistent_id, @name, @album_count, @track_count, @rating, @is_valid
            );";

        var persistentIdParam = command.Parameters.Add("@persistent_id", SqliteType.Text);
        var nameParam = command.Parameters.Add("@name", SqliteType.Text);
        var albumCountParam = command.Parameters.Add("@album_count", SqliteType.Integer);
        var trackCountParam = command.Parameters.Add("@track_count", SqliteType.Integer);
        var ratingParam = command.Parameters.Add("@rating", SqliteType.Integer);
        var isValidParam = command.Parameters.Add("@is_valid", SqliteType.Integer);

        foreach (var artist in artists)
        {
            persistentIdParam.Value = artist.PersistentId ?? $"unknown_{Guid.NewGuid():N}";
            nameParam.Value = artist.Name ?? "";
            albumCountParam.Value = artist.AlbumCount;
            trackCountParam.Value = artist.TrackCount;
            ratingParam.Value = artist.Rating;
            isValidParam.Value = artist.IsValid ? 1 : 0;

            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    private void InsertPlaylists(SqliteConnection connection, List<Playlist> playlists)
    {
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            INSERT OR REPLACE INTO playlists (
                persistent_id, name, type, track_count, play_count, is_smart,
                is_folder, is_system, created_utc, modified_utc, parent_persistent_id,
                cloud_status, share_mode, is_valid
            ) VALUES (
                @persistent_id, @name, @type, @track_count, @play_count, @is_smart,
                @is_folder, @is_system, @created_utc, @modified_utc, @parent_persistent_id,
                @cloud_status, @share_mode, @is_valid
            );";

        var persistentIdParam = command.Parameters.Add("@persistent_id", SqliteType.Text);
        var nameParam = command.Parameters.Add("@name", SqliteType.Text);
        var typeParam = command.Parameters.Add("@type", SqliteType.Text);
        var trackCountParam = command.Parameters.Add("@track_count", SqliteType.Integer);
        var playCountParam = command.Parameters.Add("@play_count", SqliteType.Integer);
        var isSmartParam = command.Parameters.Add("@is_smart", SqliteType.Integer);
        var isFolderParam = command.Parameters.Add("@is_folder", SqliteType.Integer);
        var isSystemParam = command.Parameters.Add("@is_system", SqliteType.Integer);
        var createdUtcParam = command.Parameters.Add("@created_utc", SqliteType.Text);
        var modifiedUtcParam = command.Parameters.Add("@modified_utc", SqliteType.Text);
        var parentPersistentIdParam = command.Parameters.Add("@parent_persistent_id", SqliteType.Text);
        var cloudStatusParam = command.Parameters.Add("@cloud_status", SqliteType.Integer);
        var shareModeParam = command.Parameters.Add("@share_mode", SqliteType.Integer);
        var isValidParam = command.Parameters.Add("@is_valid", SqliteType.Integer);

        foreach (var playlist in playlists)
        {
            persistentIdParam.Value = playlist.PersistentId ?? $"unknown_{Guid.NewGuid():N}";
            nameParam.Value = playlist.Name ?? "";
            typeParam.Value = playlist.Type.ToString();
            trackCountParam.Value = playlist.TrackCount;
            playCountParam.Value = playlist.PlayCount;
            isSmartParam.Value = playlist.HasSmartCriteria ? 1 : 0;
            isFolderParam.Value = playlist.IsFolder ? 1 : 0;
            isSystemParam.Value = playlist.IsSystemPlaylist ? 1 : 0;
            createdUtcParam.Value = playlist.CreatedUtc?.ToString("O") ?? (object)DBNull.Value;
            modifiedUtcParam.Value = playlist.ModifiedUtc?.ToString("O") ?? (object)DBNull.Value;
            parentPersistentIdParam.Value = playlist.ParentPersistentId ?? "";
            cloudStatusParam.Value = playlist.CloudStatus;
            shareModeParam.Value = playlist.ShareMode;
            isValidParam.Value = playlist.IsValid ? 1 : 0;

            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    private void InsertMetadata(SqliteConnection connection, MusicLibrary library)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR REPLACE INTO library_metadata (key, value) VALUES (@key, @value);";

        var keyParam = command.Parameters.Add("@key", SqliteType.Text);
        var valueParam = command.Parameters.Add("@value", SqliteType.Text);

        var metadata = new Dictionary<string, string>
        {
            { "exported_at", DateTime.UtcNow.ToString("O") },
            { "total_tracks", library.Tracks.Count.ToString() },
            { "total_albums", library.Albums.Count.ToString() },
            { "total_artists", library.Artists.Count.ToString() },
            { "total_playlists", library.Playlists.Count.ToString() },
            { "library_path", library.LibraryPath ?? string.Empty },
        };

        foreach (var kvp in metadata)
        {
            keyParam.Value = kvp.Key;
            valueParam.Value = kvp.Value;
            command.ExecuteNonQuery();
        }
    }

    private void InsertPlaylistTracks(
        SqliteConnection connection,
        List<Playlist> playlists,
        HashSet<string> knownTrackIds)
    {
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            INSERT OR REPLACE INTO playlist_tracks (
                playlist_persistent_id, track_persistent_id, position
            ) VALUES (
                @playlist_persistent_id, @track_persistent_id, @position
            );";

        var playlistIdParam = command.Parameters.Add("@playlist_persistent_id", SqliteType.Text);
        var trackIdParam = command.Parameters.Add("@track_persistent_id", SqliteType.Text);
        var positionParam = command.Parameters.Add("@position", SqliteType.Integer);

        foreach (var playlist in playlists)
        {
            if (string.IsNullOrWhiteSpace(playlist.PersistentId))
            {
                continue;
            }

            for (var index = 0; index < playlist.TrackIds.Count; index++)
            {
                var trackId = playlist.TrackIds[index];
                if (trackId == 0)
                {
                    continue;
                }

                playlistIdParam.Value = playlist.PersistentId;
                var trackPersistentId = trackId.ToString("X16");
                if (!knownTrackIds.Contains(trackPersistentId))
                {
                    continue;
                }

                trackIdParam.Value = trackPersistentId;
                positionParam.Value = index;
                command.ExecuteNonQuery();
            }
        }

        transaction.Commit();
    }
}
