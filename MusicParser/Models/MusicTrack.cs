namespace MusicParser.Models;

/// <summary>
/// Statut j'aime/j'aime pas d'une piste
/// </summary>
public enum LikeStatus
{
    /// <summary>Neutre (pas de préférence)</summary>
    Neutral = 0,
    /// <summary>Je n'aime plus (état transitoire après retrait d'un like)</summary>
    Disliked = 1,
    /// <summary>J'aime</summary>
    Liked = 2,
    /// <summary>Je n'aime pas (explicitement défini par l'utilisateur)</summary>
    DislikedExplicit = 3
}

/// <summary>
/// Représente une piste musicale dans la bibliothèque Apple Music
/// </summary>
public class MusicTrack
{
    // Identifiants
    public string? PersistentId { get; set; }  // 16-char hex ID
    public ulong TrackId { get; set; }
    
    // Métadonnées de base
    public string? Title { get; set; }
    public string? Artist { get; set; }
    public string? Album { get; set; }
    public string? AlbumArtist { get; set; }
    public string? Composer { get; set; }
    public string? Genre { get; set; }
    public string? Kind { get; set; }  // Audio codec type (MPEG, WAV, etc.)
    public string? Description { get; set; }
    public string? Category { get; set; }  // Podcasts, Audiobooks, etc.
    
    // Position dans album/album
    public int TrackNumber { get; set; }
    public int DiscNumber { get; set; }
    
    // Audio properties
    public uint Duration { get; set; }  // en millisecondes
    public int Bitrate { get; set; }  // en kbps
    public int SampleRate { get; set; }  // en Hz
    public int AudioCodec { get; set; }  // Type de codec
    public uint AudioQuality { get; set; }  // Flags qualité audio (Lossless, Hi-Res, Dolby, etc.)
    
    // Statistiques de lecture
    public uint PlayCount { get; set; }
    public uint TotalPlayCount { get; set; }  // Depuis importation
    public uint SkipCount { get; set; }
    public DateTime? LastPlayedUtc { get; set; }
    
    // Timestamps
    public DateTime? DateAddedUtc { get; set; }
    public DateTime? DateModifiedUtc { get; set; }
    
    // Préférences utilisateur
    public byte Rating { get; set; }  // 0-5 stars
    public byte LikeStatus { get; set; }  // 0=neutral, 1=dislike-old, 2=liked, 3=explicit-dislike
    public uint BookmarkedTime { get; set; }  // Pour livres audio
    
    // Cloud Music Library
    public byte CloudStatus { get; set; }  // Flags de synchronisation
    public uint CloudId { get; set; }  // iTunes Store ID
    public string? CloudDeleteReason { get; set; }  // Raison de suppression
    
    // Gapless playback
    public uint GaplessInfo { get; set; }
    
    // Musique classique (Movement)
    public int MovementNumber { get; set; }
    public int MovementCount { get; set; }
    public string? MovementName { get; set; }
    
    // Fichier
    public string? FilePath { get; set; }  // Chemin local ou URL
    public uint FileSize { get; set; }
    public string? Comment { get; set; }
    
    // Références (Persistent IDs)
    public string? AlbumPersistentId { get; set; }
    public string? ArtistPersistentId { get; set; }
    
    // Sort strings (pour affichage/tri)
    public string? SortTitle { get; set; }
    public string? SortAlbum { get; set; }
    public string? SortArtist { get; set; }
    public string? SortAlbumArtist { get; set; }
    public string? SortComposer { get; set; }
    
    // Classique
    public string? Grouping { get; set; }
    public string? WorkName { get; set; }
    
    // Validation interne
    public bool IsValid { get; set; } = true;
    public int Year { get; set; }

    public override string ToString()
    {
        return $"[{PersistentId}] {Artist} - {Title} ({Album})";
    }
    
    /// <summary>
    /// Affiche le rating en étoiles (⭐)
    /// </summary>
    public string GetRatingDisplay()
    {
        if (Rating == 0)
            return "⭐ Pas noté";
        return new string('⭐', Rating);
    }
    
    /// <summary>
    /// Retourne le statut like en emoji
    /// </summary>
    public string GetLikeStatusDisplay()
    {
        return LikeStatus switch
        {
            2 => "❤️ Aimé",
            1 => "💔 Pas aimé",
            3 => "👎 Explicitement pas aimé",
            _ => "⚪ Neutre"
        };
    }
}
