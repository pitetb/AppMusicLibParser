using MusicParser.Models;

namespace MusicParser.Parsers;

/// <summary>
/// Parser pour la liste maître d'artistes (lAma - Artist List Master)
/// Contient les références à tous les iAma (Artist Items)
/// </summary>
public class ArtistListParser : ISectionParser
{
    public string Signature => "lAma";

    public object Parse(MusicDbReader reader, uint sectionSize)
    {
        var artistList = new List<Artist>();

        try
        {
            // Offset 0-7: Unknown/Reserved
            reader.ReadUInt64LE();

            // Offset 8-11: Artist count
            uint artistCount = reader.ReadUInt32LE();

            // Offset 12-15: Unknown/Reserved
            reader.ReadUInt32LE();

            // Offset 16-99: Reserved/Unknown (84 bytes)
            byte[] reserved = reader.ReadBytes(84);

            // Lire les références à chaque artiste (iAma)
            for (uint i = 0; i < artistCount; i++)
            {
                // Chaque référence est généralement un offset ou un ID
                uint artistRef = reader.ReadUInt32LE();
                
                // Créer un placeholder Artist (sera rempli lors du parsing d'iAma)
                var artist = new Artist
                {
                    ArtistId = artistRef,
                    IsValid = true
                };
                
                artistList.Add(artist);
            }

            return artistList;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error parsing lAma artist list: {ex.Message}");
            return artistList;
        }
    }
}
