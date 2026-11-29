using MusicParser.Models;

namespace MusicParser.Parsers;

/// <summary>
/// Parser pour les éléments d'album (iama - Album Item)
/// Structure: variable avec métadonnées d'album
/// </summary>
public class AlbumItemParser : ISectionParser
{
    public string Signature => "iama";

    public object Parse(MusicDbReader reader, uint sectionSize)
    {
        var album = new Album();

        try
        {
            // Offset 0-7: Album persistent ID
            ulong albumPersistentId = reader.ReadUInt64LE();
            album.PersistentId = albumPersistentId.ToString("X16");

            // Offset 8-15: Album artist persistent ID (reference to iAma)
            ulong artistPersistentId = reader.ReadUInt64LE();
            album.ArtistPersistentId = artistPersistentId.ToString("X16");

            // Offset 16-19: Album type/kind
            uint albumType = reader.ReadUInt32LE();
            album.AlbumType = (int)albumType;

            // Offset 20-23: Release date (Apple timestamp)
            var releaseDate = reader.ReadAppleTimestamp();
            album.ReleaseDateUtc = releaseDate;

            // Offset 24-27: Rating (0-100, convert to 0-5 stars)
            uint ratingRaw = reader.ReadUInt32LE();
            album.Rating = (byte)(ratingRaw / 20);

            // Offset 28-31: Genre ID or flags
            uint genreFlags = reader.ReadUInt32LE();

            // Offset 32-35: Album artwork count
            uint artworkCount = reader.ReadUInt32LE();

            // Offset 36-39: Total track count
            uint trackCount = reader.ReadUInt32LE();
            album.TrackCount = (int)trackCount;

            // Offset 40-43: Cloud status/flags
            uint cloudStatus = reader.ReadUInt32LE();
            album.CloudStatus = (byte)cloudStatus;

            // Offset 44-47: Cloud ID (iTunes Store)
            uint cloudId = reader.ReadUInt32LE();
            album.CloudId = cloudId;

            // Offset 48-51: Album year (can be 0)
            uint year = reader.ReadUInt32LE();
            if (year > 0 && year < 2200)
                album.Year = (int)year;

            // Offset 52-55: Purchase date (Apple timestamp)
            var purchaseDate = reader.ReadAppleTimestamp();
            album.PurchaseDateUtc = purchaseDate;

            // Offset 56-59: Compilation flag + other flags
            uint compilationFlags = reader.ReadUInt32LE();
            album.IsCompilation = (compilationFlags & 0x01) != 0;

            // Offset 60-63: Unknown/Reserved
            reader.ReadUInt32LE();

            // Variable length strings follow
            
            // Album title
            uint albumTitleLength = reader.ReadUInt32LE();
            if (albumTitleLength > 0)
            {
                album.Title = reader.ReadUTF16LEStringWithLength();
            }

            // Album artist (usually same as iAma artist)
            uint albumArtistLength = reader.ReadUInt32LE();
            if (albumArtistLength > 0)
            {
                album.AlbumArtist = reader.ReadUTF16LEStringWithLength();
            }

            // Genre
            uint genreLength = reader.ReadUInt32LE();
            if (genreLength > 0)
            {
                album.Genre = reader.ReadUTF16LEStringWithLength();
            }

            // Description
            uint descriptionLength = reader.ReadUInt32LE();
            if (descriptionLength > 0)
            {
                album.Description = reader.ReadUTF16LEStringWithLength();
            }

            // Sort album name
            uint sortAlbumLength = reader.ReadUInt32LE();
            if (sortAlbumLength > 0)
            {
                album.SortTitle = reader.ReadUTF16LEStringWithLength();
            }

            // Sort album artist name
            uint sortArtistLength = reader.ReadUInt32LE();
            if (sortArtistLength > 0)
            {
                album.SortAlbumArtist = reader.ReadUTF16LEStringWithLength();
            }

            album.IsValid = true;
            return album;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error parsing iama album item: {ex.Message}");
            album.IsValid = false;
            return album;
        }
    }
}
