namespace MusicParser.Parsers;

/// <summary>
/// Interface pour les parsers de sections du format MusicDB.
/// Chaque section (hfma, itma, iama, etc.) implémente cette interface.
/// </summary>
public interface ISectionParser
{
    /// <summary>
    /// Signature de 4 octets de la section (ex: "itma", "iama", "plma")
    /// </summary>
    string Signature { get; }

    /// <summary>
    /// Parse une section à partir du lecteur binaire
    /// </summary>
    /// <param name="reader">Lecteur binaire positionné au début de la section</param>
    /// <param name="sectionSize">Taille totale de la section en octets</param>
    /// <returns>Objet parsé (Track, Album, Playlist, etc.)</returns>
    object Parse(MusicDbReader reader, uint sectionSize);
}
