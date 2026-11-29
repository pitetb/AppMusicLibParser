namespace MusicParser.Models;

/// <summary>
/// Représente un album dans la bibliothèque Apple Music
/// </summary>
public class Album
{
    // Identifiants
    public string? PersistentId { get; set; }  // 16-char hex
    public ulong AlbumId { get; set; }
    public string? ArtistPersistentId { get; set; }  // Référence à iAma

    // Métadonnées de base
    public string? Title { get; set; }
    public string? Artist { get; set; }
    public string? AlbumArtist { get; set; }
    public string? Genre { get; set; }
    public string? Description { get; set; }

    // Type d'album
    public int AlbumType { get; set; }  // 0=Album, 1=EP, 2=Single, etc.
    public bool IsCompilation { get; set; }

    // Dates
    public DateTime? ReleaseDateUtc { get; set; }
    public DateTime? PurchaseDateUtc { get; set; }
    public int Year { get; set; }

    // Pistes et statistiques
    public int TrackCount { get; set; }
    public uint ArtworkCount { get; set; }

    // Préférences utilisateur
    public byte Rating { get; set; }  // 0-5 stars

    // Cloud Music Library
    public byte CloudStatus { get; set; }
    public uint CloudId { get; set; }  // iTunes Store ID

    // Sort strings
    public string? SortTitle { get; set; }
    public string? SortAlbumArtist { get; set; }

    // Validation interne
    public bool IsValid { get; set; } = true;

    public override string ToString()
    {
        return $"[{PersistentId}] {Title} - {AlbumArtist ?? Artist ?? "Unknown"} ({TrackCount} pistes)";
    }

    /// <summary>
    /// Affiche le rating en étoiles
    /// </summary>
    public string GetRatingDisplay()
    {
        if (Rating == 0)
            return "⭐ Pas noté";
        return new string('⭐', Rating);
    }
}
