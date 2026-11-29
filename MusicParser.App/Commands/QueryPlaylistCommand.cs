using System.ComponentModel;
using System.Text.Json;
using MusicParser.App.Infrastructure;
using MusicParser.Models;
using MusicParser.Services;
using Spectre.Console;
using Spectre.Console.Cli;

namespace MusicParser.App.Commands;

public class QueryPlaylistCommand : Command<QueryPlaylistCommand.Settings>
{
    private sealed class PlaylistTrackRow
    {
        public int Position { get; init; }
        public ulong TrackId { get; init; }
        public MusicTrack? Track { get; init; }
    }

    private readonly IMusicLibraryService _musicService;

    public QueryPlaylistCommand(IMusicLibraryService musicService)
    {
        _musicService = musicService;
    }

    public class Settings : CommandSettings
    {
        [Description("Nom de playlist ou Persistent ID (optionnel)")]
        [CommandArgument(0, "[query]")]
        public string? Query { get; set; }

        [Description("Chemin vers le fichier Library.musicdb")]
        [CommandOption("-f|--file <FILE>")]
        public string? LibraryPath { get; set; }

        [CommandOption("--json")]
        [Description("Affiche le résultat au format JSON")]
        public bool Json { get; set; }
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        try
        {
            var libraryPath = settings.LibraryPath ?? LibraryPathResolver.GetDefaultLibraryPath();
            if (!File.Exists(libraryPath))
            {
                AnsiConsole.MarkupLine($"[red]❌ Fichier introuvable: {libraryPath}[/]");
                return 1;
            }

            var library = _musicService.ParseLibrary(libraryPath);
            var query = settings.Query?.Trim();

            if (string.IsNullOrEmpty(query))
            {
                if (settings.Json)
                {
                    var options = new JsonSerializerOptions { WriteIndented = true };
                    Console.WriteLine(JsonSerializer.Serialize(library.Playlists, options));
                    return 0;
                }

                var listTable = new Table()
                    .Border(TableBorder.Rounded)
                    .AddColumn("Persistent ID")
                    .AddColumn("Type")
                    .AddColumn("Pistes")
                    .AddColumn("Nom");

                foreach (var pl in library.Playlists.OrderBy(p => p.Name))
                {
                    listTable.AddRow(
                        pl.PersistentId ?? "",
                        pl.Type.ToString(),
                        pl.TrackCount.ToString("N0"),
                        pl.Name ?? "");
                }

                AnsiConsole.MarkupLine($"[green]✓ {library.Playlists.Count} playlist(s)[/]");
                AnsiConsole.Write(listTable);
                return 0;
            }

            var playlist = library.Playlists.FirstOrDefault(p =>
                string.Equals(p.PersistentId, query, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p.Name, query, StringComparison.OrdinalIgnoreCase) ||
                (p.Name?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false));

            if (playlist is null)
            {
                AnsiConsole.MarkupLine($"[yellow]Aucune playlist trouvée pour '{Markup.Escape(query)}'[/]");
                return 0;
            }

            var tracksById = library.Tracks.ToDictionary(t => t.TrackId);
            var trackRows = playlist.TrackIds
                .Select((id, idx) =>
                {
                    tracksById.TryGetValue(id, out var track);
                    return new PlaylistTrackRow
                    {
                        Position = idx + 1,
                        TrackId = id,
                        Track = track
                    };
                })
                .ToList();

            if (settings.Json)
            {
                var payload = new
                {
                    playlist,
                    tracks = trackRows.Select(t => new
                    {
                        t.Position,
                        t.TrackId,
                        Title = t.Track?.Title,
                        Artist = t.Track?.Artist,
                        Album = t.Track?.Album
                    })
                };
                var options = new JsonSerializerOptions { WriteIndented = true };
                Console.WriteLine(JsonSerializer.Serialize(payload, options));
                return 0;
            }

            ShowPlaylistDetails(playlist, trackRows);
            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]❌ Erreur: {ex.Message}[/]");
            return 1;
        }
    }

    private static void ShowPlaylistDetails(Playlist playlist, List<PlaylistTrackRow> trackRows)
    {
        var details = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Propriété")
            .AddColumn("Valeur");

        details.AddRow("Persistent ID", playlist.PersistentId ?? "");
        details.AddRow("Nom", playlist.Name ?? "");
        details.AddRow("Type", playlist.Type.ToString());
        details.AddRow("Parent", playlist.ParentPersistentId ?? "<racine>");
        details.AddRow("Pistes déclarées", playlist.TrackCount.ToString("N0"));
        details.AddRow("Pistes parsées", trackRows.Count.ToString("N0"));
        details.AddRow("Smart playlist", playlist.HasSmartCriteria ? "Oui" : "Non");

        AnsiConsole.Write(details);

        var tracksTable = new Table()
            .Border(TableBorder.Rounded)
            .Title("[bold]Pistes[/]")
            .AddColumn("#")
            .AddColumn("Titre")
            .AddColumn("Artiste")
            .AddColumn("Album");

        foreach (var row in trackRows.Take(50))
        {
            var title = row.Track?.Title is null
                ? $"[dim]TrackId {row.TrackId:X16}[/]"
                : Markup.Escape(row.Track.Title);
            var artist = row.Track?.Artist is null ? string.Empty : Markup.Escape(row.Track.Artist);
            var album = row.Track?.Album is null ? string.Empty : Markup.Escape(row.Track.Album);

            tracksTable.AddRow(
                row.Position.ToString(),
                title,
                artist,
                album);
        }

        AnsiConsole.Write(tracksTable);
        if (trackRows.Count > 50)
        {
            AnsiConsole.MarkupLine($"[dim]... {trackRows.Count - 50} piste(s) supplémentaire(s)[/]");
        }
    }
}
