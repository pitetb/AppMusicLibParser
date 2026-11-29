namespace MusicParser.Models;

/// <summary>
/// Type de playlist
/// </summary>
public enum PlaylistType
{
    Manual,      // Playlist manuelle créée par l'utilisateur
    Smart,       // Playlist intelligente avec critères automatiques
    System,      // Playlist système (Bibliothèque, Téléchargés, etc.)
    Folder,      // Dossier contenant d'autres playlists
    Catalog      // Playlist du catalogue Apple Music
}

/// <summary>
/// Représente une playlist dans la bibliothèque Apple Music
/// </summary>
public class Playlist
{
    // Identifiants
    public string? PersistentId { get; set; }  // 16-char hex
    public ulong PlaylistId { get; set; }
    public string? ParentPersistentId { get; set; }  // Référence au dossier parent

    // Métadonnées de base
    public string? Name { get; set; }
    public string? Description { get; set; }

    // Type et flags
    public PlaylistType Type { get; set; }
    public int DistinguishedKind { get; set; }  // 0=normal, autres=special (Genius, etc.)
    public bool HasSmartCriteria { get; set; }
    public bool IsMaster { get; set; }  // True si c'est la playlist Master
    public bool IsFolder { get; set; }  // True si c'est un dossier
    public bool IsSystemPlaylist { get; set; }

    // Pistes
    public int TrackCount { get; set; }
    public List<ulong> TrackIds { get; set; } = new();
    public List<string> TrackPersistentIds { get; set; } = new();

    // Statistiques
    public uint PlayCount { get; set; }
    public DateTime? LastPlayedUtc { get; set; }

    // Dates
    public DateTime? CreatedUtc { get; set; }
    public DateTime? ModifiedUtc { get; set; }

    // Smart Playlist criteria (si applicable)
    public List<SmartPlaylistRule> SmartRules { get; set; } = new();
    public bool SmartLiveUpdating { get; set; }
    public bool SmartMatchOnlyCheckedItems { get; set; }

    // Cloud/Sharing info
    public byte CloudStatus { get; set; }
    public string? CloudId { get; set; }
    public int ShareMode { get; set; }  // 0=personal, 1=shared, etc.

    // Validation interne
    public bool IsValid { get; set; } = true;

    public override string ToString()
    {
        var typeStr = Type switch
        {
            PlaylistType.Smart => "📊 Smart",
            PlaylistType.Folder => "📁 Folder",
            PlaylistType.System => "⚙️ System",
            PlaylistType.Catalog => "🎵 Catalog",
            _ => "✓"
        };
        return $"[{PersistentId}] {typeStr} {Name} ({TrackCount} pistes)";
    }
}

/// <summary>
/// Représente une règle d'une playlist intelligente
/// </summary>
public class SmartPlaylistRule
{
    public string? Field { get; set; }  // e.g., "Artist", "Rating", "PlayCount"
    public string? Operator { get; set; }  // e.g., "is", "contains", "greater than"
    public string? Value { get; set; }
    public bool IsNegated { get; set; }
    public int NestingDepth { get; set; }

    public override string ToString()
    {
        var negation = IsNegated ? "NOT " : "";
        return $"{negation}{Field} {Operator} {Value}";
    }
}
