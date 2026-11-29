using MusicParser.Models;

namespace MusicParser.Parsers;

/// <summary>
/// Parser pour la liste maître de pistes (ltma - Track List Master)
/// Contient les références à tous les itma (Track Items)
/// </summary>
public class TrackListParser : ISectionParser
{
    public string Signature => "ltma";

    public object Parse(MusicDbReader reader, uint sectionSize)
    {
        var trackList = new List<MusicTrack>();

        try
        {
            // Offset 0-7: Unknown/Reserved
            reader.ReadUInt64LE();

            // Offset 8-11: Track count
            uint trackCount = reader.ReadUInt32LE();

            // Offset 12-15: Unknown/Reserved
            reader.ReadUInt32LE();

            // Offset 16-91: Reserved/Unknown (76 bytes)
            byte[] reserved = reader.ReadBytes(76);

            // Lire les références à chaque piste (itma)
            for (uint i = 0; i < trackCount; i++)
            {
                // Chaque référence est généralement un offset ou un ID
                uint trackRef = reader.ReadUInt32LE();
                
                // Créer un placeholder Track (sera rempli lors du parsing d'itma)
                var track = new MusicTrack
                {
                    TrackId = trackRef,
                    IsValid = true
                };
                
                trackList.Add(track);
            }

            return trackList;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error parsing ltma track list: {ex.Message}");
            return trackList;
        }
    }
}
