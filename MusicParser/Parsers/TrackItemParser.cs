using System.Text;
using MusicParser.Models;

namespace MusicParser.Parsers;

/// <summary>
/// Parser pour les éléments de piste (itma - Track Item)
/// Structure: 452 bytes avec 40+ champs
/// </summary>
public class TrackItemParser : ISectionParser
{
    public string Signature => "itma";

    public object Parse(MusicDbReader reader, uint sectionSize)
    {
        var track = new MusicTrack();

        try
        {
            var startPos = reader.Position;
            
            // Offset 0-7: Persistent ID
            ulong persistentId = reader.ReadUInt64LE();
            if (persistentId == 0 || persistentId > ulong.MaxValue / 2)
            {
                // Invalid track ID, might indicate wrong parsing position
                reader.Seek(startPos);
                return track;
            }
            track.PersistentId = persistentId.ToString("X16");

            // Offset 8-15: Album Persistent ID
            ulong albumPersistentId = reader.ReadUInt64LE();
            track.AlbumPersistentId = albumPersistentId.ToString("X16");

            // Offset 16-23: Track number within album
            uint trackNumber = reader.ReadUInt32LE();
            uint discNumber = reader.ReadUInt32LE();
            track.TrackNumber = (int)trackNumber;
            track.DiscNumber = (int)discNumber;

            // Offset 24-27: Duration in milliseconds
            uint durationMs = reader.ReadUInt32LE();
            track.Duration = durationMs;

            // Offset 28-31: File size
            uint fileSize = reader.ReadUInt32LE();

            // Offset 32-35: Bitrate
            uint bitrate = reader.ReadUInt32LE();
            track.Bitrate = (int)bitrate;

            // Offset 36-39: Sample rate
            uint sampleRate = reader.ReadUInt32LE();
            track.SampleRate = (int)sampleRate;

            // Offset 40-43: Play count
            uint playCount = reader.ReadUInt32LE();
            track.PlayCount = playCount;

            // Offset 44-47: Last played timestamp (Apple HFS+)
            var lastPlayed = reader.ReadAppleTimestamp();
            track.LastPlayedUtc = lastPlayed;

            // Offset 48-51: Rating (0-5 stars, stored as 0-100)
            uint ratingRaw = reader.ReadUInt32LE();
            track.Rating = (byte)(ratingRaw / 20);  // Convertir 0-100 en 0-5

            // Offset 52-55: Like status
            // 0 = neutral, 1 = dislike (ancien like retiré), 2 = liked, 3 = explicit dislike
            uint likeStatus = reader.ReadUInt32LE();
            track.LikeStatus = (byte)likeStatus;

            // Offset 56-59: Date added
            var dateAdded = reader.ReadAppleTimestamp();
            track.DateAddedUtc = dateAdded;

            // Offset 60-63: Date modified
            reader.ReadUInt32LE();  // Ignorer pour l'instant

            // Offset 64-67: Skip count
            uint skipCount = reader.ReadUInt32LE();
            track.SkipCount = skipCount;

            // Offset 68-71: Bookmarked time (si livre audio)
            reader.ReadUInt32LE();

            // Offset 72-75: Total play count (depuis importation)
            uint totalPlayCount = reader.ReadUInt32LE();

            // Offset 76-79: Cloud status flags
            uint cloudStatus = reader.ReadUInt32LE();
            track.CloudStatus = (byte)cloudStatus;

            // Offset 80-83: Cloud ID (iTunes Store)
            uint cloudId = reader.ReadUInt32LE();

            // Offset 84-87: Gapless info
            uint gaplessInfo = reader.ReadUInt32LE();

            // Offset 88-91: Audio codec type
            uint codecType = reader.ReadUInt32LE();
            track.AudioCodec = (int)codecType;

            // Offset 92-95: Audio quality
            uint audioQuality = reader.ReadUInt32LE();

            // Offset 96-99: Movement count (musique classique)
            uint movementCount = reader.ReadUInt32LE();
            track.MovementCount = (int)movementCount;

            // Offset 100-103: Movement number
            uint movementNumber = reader.ReadUInt32LE();
            track.MovementNumber = (int)movementNumber;

            // Offset 104-107: Track title offset/length (variable string)
            uint titleLength = reader.ReadUInt32LE();
            if (titleLength > 0)
            {
                var titleBytes = reader.ReadBytes((int)titleLength);
                track.Title = Encoding.Unicode.GetString(titleBytes).TrimEnd('\0');
            }

            // Offset variable: Artist name (string)
            uint artistLength = reader.ReadUInt32LE();
            if (artistLength > 0)
            {
                var artistBytes = reader.ReadBytes((int)artistLength);
                track.Artist = Encoding.Unicode.GetString(artistBytes).TrimEnd('\0');
            }

            // Album (string)
            uint albumLength = reader.ReadUInt32LE();
            if (albumLength > 0)
            {
                var albumBytes = reader.ReadBytes((int)albumLength);
                track.Album = Encoding.Unicode.GetString(albumBytes).TrimEnd('\0');
            }

            // Album artist (string)
            uint albumArtistLength = reader.ReadUInt32LE();
            if (albumArtistLength > 0)
            {
                var albumArtistBytes = reader.ReadBytes((int)albumArtistLength);
                track.AlbumArtist = Encoding.Unicode.GetString(albumArtistBytes).TrimEnd('\0');
            }

            // Genre (string)
            uint genreLength = reader.ReadUInt32LE();
            if (genreLength > 0)
            {
                var genreBytes = reader.ReadBytes((int)genreLength);
                track.Genre = Encoding.Unicode.GetString(genreBytes).TrimEnd('\0');
            }

            // Kind/Format (string)
            uint kindLength = reader.ReadUInt32LE();
            if (kindLength > 0)
            {
                var kindBytes = reader.ReadBytes((int)kindLength);
                track.Kind = Encoding.Unicode.GetString(kindBytes).TrimEnd('\0');
            }

            // Description (string)
            uint descriptionLength = reader.ReadUInt32LE();
            if (descriptionLength > 0)
            {
                var descriptionBytes = reader.ReadBytes((int)descriptionLength);
                track.Description = Encoding.Unicode.GetString(descriptionBytes).TrimEnd('\0');
            }

            // Category (string)
            uint categoryLength = reader.ReadUInt32LE();
            if (categoryLength > 0)
            {
                var categoryBytes = reader.ReadBytes((int)categoryLength);
                track.Category = Encoding.Unicode.GetString(categoryBytes).TrimEnd('\0');
            }

            // Composer (string)
            uint composerLength = reader.ReadUInt32LE();
            if (composerLength > 0)
            {
                var composerBytes = reader.ReadBytes((int)composerLength);
                track.Composer = Encoding.Unicode.GetString(composerBytes).TrimEnd('\0');
            }

            // Movement name (string)
            uint movementNameLength = reader.ReadUInt32LE();
            if (movementNameLength > 0)
            {
                var movementNameBytes = reader.ReadBytes((int)movementNameLength);
                track.MovementName = Encoding.Unicode.GetString(movementNameBytes).TrimEnd('\0');
            }

            // File path/URL (string)
            uint filePathLength = reader.ReadUInt32LE();
            if (filePathLength > 0)
            {
                var filePathBytes = reader.ReadBytes((int)filePathLength);
                track.FilePath = Encoding.Unicode.GetString(filePathBytes).TrimEnd('\0');
            }

            // Enrich with defaults
            track.IsValid = true;

            return track;
        }
        catch (Exception ex)
        {
            // Log parsing error but continue
            Console.WriteLine($"Error parsing track item: {ex.Message}");
            track.IsValid = false;
            return track;
        }
    }
}
