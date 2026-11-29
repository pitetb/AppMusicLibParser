using MusicParser.Models;

namespace MusicParser.Parsers;

/// <summary>
/// Parser pour la liste maître de playlists (lPma - Playlist List Master)
/// Contient les références à toutes les Plst (Playlist Items)
/// </summary>
public class PlaylistListParser : ISectionParser
{
    public string Signature => "lPma";

    public object Parse(MusicDbReader reader, uint sectionSize)
    {
        var playlistList = new List<Playlist>();

        try
        {
            // Offset 0-7: Unknown/Reserved
            reader.ReadUInt64LE();

            // Offset 8-11: Playlist count
            uint playlistCount = reader.ReadUInt32LE();

            // Offset 12-15: Unknown/Reserved
            reader.ReadUInt32LE();

            // Offset 16-191: Reserved/Unknown (176 bytes)
            byte[] reserved = reader.ReadBytes(176);

            // Lire les références à chaque playlist
            for (uint i = 0; i < playlistCount; i++)
            {
                // Chaque référence est généralement un offset ou un ID
                uint playlistRef = reader.ReadUInt32LE();
                
                // Créer un placeholder Playlist (sera rempli lors du parsing d'Plst)
                var playlist = new Playlist
                {
                    PlaylistId = playlistRef,
                    IsValid = true
                };
                
                playlistList.Add(playlist);
            }

            return playlistList;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error parsing lPma playlist list: {ex.Message}");
            return playlistList;
        }
    }
}
