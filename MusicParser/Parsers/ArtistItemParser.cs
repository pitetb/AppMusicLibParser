using MusicParser.Models;

namespace MusicParser.Parsers;

/// <summary>
/// Parser pour les éléments d'artiste (iAma - Artist Item)
/// Structure: variable avec métadonnées d'artiste
/// </summary>
public class ArtistItemParser : ISectionParser
{
    public string Signature => "iAma";

    public object Parse(MusicDbReader reader, uint sectionSize)
    {
        var artist = new Artist();

        try
        {
            // Offset 0-7: Artist persistent ID
            ulong artistPersistentId = reader.ReadUInt64LE();
            artist.PersistentId = artistPersistentId.ToString("X16");

            // Offset 8-11: Unknown/Reserved
            reader.ReadUInt32LE();

            // Offset 12-15: Rating (0-100, convert to 0-5 stars)
            uint ratingRaw = reader.ReadUInt32LE();
            artist.Rating = (byte)(ratingRaw / 20);

            // Offset 16-19: Album count (approximate)
            uint albumCount = reader.ReadUInt32LE();
            artist.AlbumCount = (int)albumCount;

            // Offset 20-23: Track count (approximate)
            uint trackCount = reader.ReadUInt32LE();
            artist.TrackCount = (int)trackCount;

            // Offset 24-27: Cloud ID (iTunes Store)
            uint cloudId = reader.ReadUInt32LE();
            artist.CloudId = cloudId;

            // Offset 28-31: Unknown/Reserved
            reader.ReadUInt32LE();

            // Offset 32-35: Unknown/Reserved
            reader.ReadUInt32LE();

            // Variable length strings follow

            // Artist name
            uint artistNameLength = reader.ReadUInt32LE();
            if (artistNameLength > 0)
            {
                artist.Name = reader.ReadUTF16LEStringWithLength();
            }

            // Sort artist name
            uint sortArtistLength = reader.ReadUInt32LE();
            if (sortArtistLength > 0)
            {
                artist.SortName = reader.ReadUTF16LEStringWithLength();
            }

            artist.IsValid = true;
            return artist;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error parsing iAma artist item: {ex.Message}");
            artist.IsValid = false;
            return artist;
        }
    }
}
