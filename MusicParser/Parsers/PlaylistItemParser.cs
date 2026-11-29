using MusicParser.Models;

namespace MusicParser.Parsers;

/// <summary>
/// Parser pour les éléments de playlist (Plst - Playlist Item)
/// Contient les métadonnées et pistes d'une playlist spécifique
/// </summary>
public class PlaylistItemParser : ISectionParser
{
    public string Signature => "Plst";

    public object Parse(MusicDbReader reader, uint sectionSize)
    {
        var playlist = new Playlist { IsValid = false };

        try
        {
            var startPos = reader.Position;

            // Offset 0-7: Persistent ID
            ulong persistentId = reader.ReadUInt64LE();
            playlist.PersistentId = persistentId.ToString("X16");

            // Offset 8-15: Parent playlist persistent ID (or 0 if none)
            ulong parentId = reader.ReadUInt64LE();
            if (parentId != 0)
            {
                playlist.ParentPersistentId = parentId.ToString("X16");
            }

            // Offset 16-19: Playlist name length
            uint nameLength = reader.ReadUInt32LE();
            
            // Offset 20: Playlist name (UTF-16LE)
            playlist.Name = reader.ReadUTF16LEString((int)nameLength);

            // Offset 20 + nameLength: Description length
            uint descLength = reader.ReadUInt32LE();
            if (descLength > 0)
            {
                playlist.Description = reader.ReadUTF16LEString((int)descLength);
            }

            // Playlist type
            byte typeValue = reader.ReadByte();
            playlist.Type = typeValue switch
            {
                0x0 => PlaylistType.Manual,
                0x4 => PlaylistType.Smart,
                0x8 => PlaylistType.Folder,
                0x20 => PlaylistType.System,
                0x40 => PlaylistType.Catalog,
                _ => PlaylistType.Manual
            };

            // Distinguished kind (0 for normal, specific values for special playlists)
            byte distinguishedKind = reader.ReadByte();
            playlist.DistinguishedKind = distinguishedKind;

            // Flags
            byte flags = reader.ReadByte();
            playlist.HasSmartCriteria = (flags & 0x01) != 0;
            playlist.IsFolder = (flags & 0x02) != 0;
            playlist.IsSystemPlaylist = (flags & 0x04) != 0;
            playlist.SmartLiveUpdating = (flags & 0x08) != 0;
            playlist.SmartMatchOnlyCheckedItems = (flags & 0x10) != 0;

            // Padding/Reserved
            byte reserved = reader.ReadByte();

            // Offset +16: Track count
            uint trackCount = reader.ReadUInt32LE();
            playlist.TrackCount = (int)trackCount;

            // Offset +20: Play count
            uint playCount = reader.ReadUInt32LE();
            playlist.PlayCount = playCount;

            // Offset +24: Last played timestamp (Apple HFS+)
            uint lastPlayedRaw = reader.ReadUInt32LE();
            playlist.LastPlayedUtc = reader.AppleTimestampToDateTime(lastPlayedRaw);

            // Offset +28: Created timestamp
            uint createdRaw = reader.ReadUInt32LE();
            playlist.CreatedUtc = reader.AppleTimestampToDateTime(createdRaw);

            // Offset +32: Modified timestamp
            uint modifiedRaw = reader.ReadUInt32LE();
            playlist.ModifiedUtc = reader.AppleTimestampToDateTime(modifiedRaw);

            // Offset +36: Cloud status
            byte cloudStatus = reader.ReadByte();
            playlist.CloudStatus = cloudStatus;

            // Cloud ID length
            uint cloudIdLength = reader.ReadByte();
            if (cloudIdLength > 0)
            {
                playlist.CloudId = reader.ReadUTF16LEString((int)cloudIdLength);
            }

            // Share mode
            byte shareMode = reader.ReadByte();
            playlist.ShareMode = shareMode;

            // Padding
            byte padding = reader.ReadByte();

            // Track persistent IDs
            for (uint i = 0; i < trackCount; i++)
            {
                ulong trackPersistentId = reader.ReadUInt64LE();
                playlist.TrackPersistentIds.Add(trackPersistentId.ToString("X16"));
            }

            playlist.IsValid = true;
            return playlist;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error parsing Plst playlist item: {ex.Message}");
            return playlist;
        }
    }
}
