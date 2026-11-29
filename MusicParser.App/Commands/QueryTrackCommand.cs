using System.ComponentModel;
using System.Text.Json;
using MusicParser.App.Infrastructure;
using MusicParser.Services;
using Spectre.Console;
using Spectre.Console.Cli;

namespace MusicParser.App.Commands;

public class QueryTrackCommand : Command<QueryTrackCommand.Settings>
{
    private readonly IMusicLibraryService _musicService;

    public QueryTrackCommand(IMusicLibraryService musicService)
    {
        _musicService = musicService;
    }

    public class Settings : CommandSettings
    {
        [Description("ID persistant (16 hex) ou texte à rechercher")]
        [CommandArgument(0, "<query>")]
        public string Query { get; set; } = "";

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
            var query = settings.Query.Trim();

            var matches = library.Tracks
                .Where(t =>
                    string.Equals(t.PersistentId, query, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(t.TrackId.ToString("X16"), query, StringComparison.OrdinalIgnoreCase) ||
                    (t.Title?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (t.Artist?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (t.Album?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();

            if (settings.Json)
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                Console.WriteLine(JsonSerializer.Serialize(matches, options));
                return 0;
            }

            AnsiConsole.MarkupLine($"[green]✓ {matches.Count} piste(s) trouvée(s) pour[/] [yellow]\"{Markup.Escape(query)}\"[/]");
            if (matches.Count == 0)
            {
                return 0;
            }

            var table = new Table()
                .Border(TableBorder.Rounded)
                .AddColumn("Persistent ID")
                .AddColumn("Artiste")
                .AddColumn("Titre")
                .AddColumn("Album")
                .AddColumn(new TableColumn("Lectures").RightAligned());

            foreach (var track in matches.Take(50))
            {
                table.AddRow(
                    track.PersistentId ?? track.TrackId.ToString("X16"),
                    track.Artist ?? "",
                    track.Title ?? "",
                    track.Album ?? "",
                    track.PlayCount.ToString("N0"));
            }

            AnsiConsole.Write(table);
            if (matches.Count > 50)
            {
                AnsiConsole.MarkupLine($"[dim]... {matches.Count - 50} piste(s) supplémentaire(s)[/]");
            }

            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]❌ Erreur: {ex.Message}[/]");
            return 1;
        }
    }
}
