using MusicParser.Models;

namespace MusicParser.Parsers;

/// <summary>
/// Parser pour la playlist maître (plma - Playlist Master)
/// Contient les références à toutes les lPma (Playlist List Masters)
/// </summary>
public class PlaylistMasterParser : ISectionParser
{
    public string Signature => "plma";

    public object Parse(MusicDbReader reader, uint sectionSize)
    {
        var playlists = new List<Playlist>();

        try
        {
            // Offset 0-7: Unknown/Reserved
            reader.ReadUInt64LE();

            // Offset 8-11: Playlist count (including master)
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
                
                // Créer un placeholder Playlist
                var playlist = new Playlist
                {
                    PlaylistId = playlistRef,
                    IsMaster = (i == 0),  // La première est généralement la Master
                    IsValid = true
                };
                
                playlists.Add(playlist);
            }

            return playlists;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error parsing plma playlist master: {ex.Message}");
            return playlists;
        }
    }
}
