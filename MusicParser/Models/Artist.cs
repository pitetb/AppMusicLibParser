namespace MusicParser.Models;

/// <summary>
/// Représente un artiste dans la bibliothèque Apple Music
/// </summary>
public class Artist
{
    // Identifiants
    public string? PersistentId { get; set; }  // 16-char hex
    public ulong ArtistId { get; set; }

    // Métadonnées de base
    public string? Name { get; set; }
    public string? SortName { get; set; }

    // Statistiques
    public int AlbumCount { get; set; }
    public int TrackCount { get; set; }

    // Préférences utilisateur
    public byte Rating { get; set; }  // 0-5 stars

    // Cloud Music Library
    public uint CloudId { get; set; }  // iTunes Store ID

    // Validation interne
    public bool IsValid { get; set; } = true;

    public override string ToString()
    {
        return $"[{PersistentId}] {Name} ({AlbumCount} albums, {TrackCount} pistes)";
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
