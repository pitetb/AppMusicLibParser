using MusicParser.Models;

namespace MusicParser.Parsers;

/// <summary>
/// Parser pour l'en-tête de la librairie (hfma - Header)
/// Structure: 160 bytes fixe avec métadonnées globales
/// </summary>
public class HfmaParser : ISectionParser
{
    public string Signature => "hfma";

    public object Parse(MusicDbReader reader, uint sectionSize)
    {
        var metadata = new LibraryMetadata();

        try
        {
            // Offset 0-7: Library persistent ID
            ulong libPersistentId = reader.ReadUInt64LE();
            metadata.LibraryPersistentId = libPersistentId.ToString("X16");

            // Offset 8-15: iTunes persistent ID (peut être différent)
            ulong iTunesPersistentId = reader.ReadUInt64LE();
            metadata.ITunesPersistentId = iTunesPersistentId.ToString("X16");

            // Offset 16-19: Library ID counter
            uint libraryIdCounter = reader.ReadUInt32LE();
            metadata.LibraryIdCounter = libraryIdCounter;

            // Offset 20-23: Unknown/Reserved
            reader.ReadUInt32LE();

            // Offset 24-27: Date library created (Apple timestamp)
            var dateCreated = reader.ReadAppleTimestamp();
            metadata.DateCreatedUtc = dateCreated;

            // Offset 28-31: Date modified (Apple timestamp)
            var dateModified = reader.ReadAppleTimestamp();
            metadata.DateModifiedUtc = dateModified;

            // Offset 32-35: Track count
            uint trackCount = reader.ReadUInt32LE();
            metadata.TotalTracks = trackCount;

            // Offset 36-39: Album count
            uint albumCount = reader.ReadUInt32LE();
            metadata.TotalAlbums = albumCount;

            // Offset 40-43: Artist count
            uint artistCount = reader.ReadUInt32LE();
            metadata.TotalArtists = artistCount;

            // Offset 44-47: Playlist count
            uint playlistCount = reader.ReadUInt32LE();
            metadata.TotalPlaylists = playlistCount;

            // Offset 48-51: Unknown/Reserved
            reader.ReadUInt32LE();

            // Offset 52-55: Genius mixes count
            uint geniusCount = reader.ReadUInt32LE();
            metadata.GeniusMixes = geniusCount;

            // Offset 56-59: Master playlist ID (reference)
            uint masterPlaylistId = reader.ReadUInt32LE();

            // Offset 60-63: Unknown/Reserved
            reader.ReadUInt32LE();

            // Offset 64-67: Library major version
            uint majorVersion = reader.ReadUInt32LE();
            metadata.MajorVersion = majorVersion;

            // Offset 68-71: Library minor version
            uint minorVersion = reader.ReadUInt32LE();
            metadata.MinorVersion = minorVersion;

            // Offset 72-75: Codec version (?) or unknown
            uint codecVersion = reader.ReadUInt32LE();

            // Offset 76-79: Library revision hash low 32 bits
            uint libraryRevisionHashLow = reader.ReadUInt32LE();

            // Offset 80-83: Library revision hash high 32 bits
            uint libraryRevisionHashHigh = reader.ReadUInt32LE();
            metadata.LibraryRevisionHash = $"{libraryRevisionHashHigh:X8}{libraryRevisionHashLow:X8}";

            // Offset 84-87: Unknown/Reserved
            reader.ReadUInt32LE();

            // Offset 88-91: Unknown/Reserved
            reader.ReadUInt32LE();

            // Offset 92-95: Timezone offset in seconds (usually 3600 for +1:00)
            int timezoneOffset = reader.ReadInt32LE();
            metadata.TimezoneOffsetSeconds = timezoneOffset;

            // Offset 96-99: Format version (like 15.10 or 23.1)
            uint formatVersionRaw = reader.ReadUInt32LE();
            // Encode as Major.Minor (e.g., 15.10)
            uint formatMajor = (formatVersionRaw >> 16) & 0xFFFF;
            uint formatMinor = formatVersionRaw & 0xFFFF;
            metadata.FormatVersion = $"{formatMajor}.{formatMinor}";

            // Offset 100-103: Library features/flags
            uint libraryFlags = reader.ReadUInt32LE();
            metadata.LibraryFlags = libraryFlags;

            // Offset 104-107: Unknown/Reserved
            reader.ReadUInt32LE();

            // Offset 108-111: Unknown/Reserved
            reader.ReadUInt32LE();

            // Offset 112-115: Unknown/Reserved
            reader.ReadUInt32LE();

            // Offset 116-119: Unknown/Reserved
            reader.ReadUInt32LE();

            // Offset 120-127: Library revision hash (8 bytes)
            reader.ReadUInt64LE();

            // Offset 128-159: Reserved/Unknown (32 bytes)
            byte[] reserved = reader.ReadBytes(32);

            metadata.IsValid = true;
            return metadata;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error parsing hfma header: {ex.Message}");
            metadata.IsValid = false;
            return metadata;
        }
    }
}

/// <summary>
/// Métadonnées de la librairie (depuis la section hfma)
/// </summary>
public class LibraryMetadata
{
    public string? LibraryPersistentId { get; set; }  // 16-char hex
    public string? ITunesPersistentId { get; set; }  // 16-char hex
    
    public uint LibraryIdCounter { get; set; }
    
    public DateTime? DateCreatedUtc { get; set; }
    public DateTime? DateModifiedUtc { get; set; }
    
    public uint TotalTracks { get; set; }
    public uint TotalAlbums { get; set; }
    public uint TotalArtists { get; set; }
    public uint TotalPlaylists { get; set; }
    public uint GeniusMixes { get; set; }
    
    public uint MajorVersion { get; set; }
    public uint MinorVersion { get; set; }
    
    public string? LibraryRevisionHash { get; set; }  // 16-char hex
    
    public int TimezoneOffsetSeconds { get; set; }  // e.g., 3600 for +01:00
    
    public string? FormatVersion { get; set; }  // e.g., "15.10" or "23.1"
    
    public uint LibraryFlags { get; set; }
    
    public bool IsValid { get; set; }

    public TimeSpan TimezoneOffset => TimeSpan.FromSeconds(TimezoneOffsetSeconds);

    public override string ToString()
    {
        return $"MusicDB v{FormatVersion} - {TotalTracks} tracks, {TotalAlbums} albums, {TotalArtists} artists";
    }
}
