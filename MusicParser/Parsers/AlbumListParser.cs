using MusicParser.Models;

namespace MusicParser.Parsers;

/// <summary>
/// Parser pour la liste maître d'albums (lama - Album List Master)
/// Contient les références à tous les iama (Album Items)
/// </summary>
public class AlbumListParser : ISectionParser
{
    public string Signature => "lama";

    public object Parse(MusicDbReader reader, uint sectionSize)
    {
        var albumList = new List<Album>();

        try
        {
            // Offset 0-7: Unknown/Reserved
            reader.ReadUInt64LE();

            // Offset 8-11: Album count
            uint albumCount = reader.ReadUInt32LE();

            // Offset 12-15: Unknown/Reserved
            reader.ReadUInt32LE();

            // Offset 16-47: Reserved/Unknown (32 bytes)
            byte[] reserved = reader.ReadBytes(32);

            // Lire les références à chaque album (iama)
            for (uint i = 0; i < albumCount; i++)
            {
                // Chaque référence est généralement un offset ou un ID
                // Dans le format simplifiée, on lit juste un marqueur/offset
                uint albumRef = reader.ReadUInt32LE();
                
                // Créer un placeholder Album (sera rempli lors du parsing d'iama)
                var album = new Album
                {
                    AlbumId = albumRef,
                    IsValid = true
                };
                
                albumList.Add(album);
            }

            return albumList;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error parsing lama album list: {ex.Message}");
            return albumList;
        }
    }
}
