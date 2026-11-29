using MusicParser.Export;
using MusicParser.Services;
using Spectre.Console;

namespace MusicParser.App.Commands;

public class ExportCommand
{
    private readonly IMusicLibraryService _musicService;
    private readonly string _libraryPath;
    private readonly string? _outputPath;
    private readonly string _format;  // "sqlite", "json", "json-compact"

    public ExportCommand(IMusicLibraryService musicService, string libraryPath, string? outputPath, string format = "sqlite")
    {
        _musicService = musicService;
        _libraryPath = libraryPath;
        _outputPath = outputPath;
        _format = format.ToLower();
    }

    public int Execute()
    {
        // Validate library file
        if (!File.Exists(_libraryPath))
        {
            AnsiConsole.MarkupLine($"[red]❌ Erreur: Le fichier n'existe pas:[/]\n  {_libraryPath}");
            return 1;
        }

        // Determine output path
        string outputPath = _outputPath ?? GenerateDefaultOutputPath(_libraryPath, _format);

        try
        {
            AnsiConsole.MarkupLine("[bold cyan]📁 Parsing library...[/]");
            var library = _musicService.ParseLibrary(_libraryPath);

            AnsiConsole.MarkupLine($"[green]✅ Parsed: {library.Tracks.Count:N0} tracks, {library.Albums.Count:N0} albums[/]");
            AnsiConsole.MarkupLine($"[bold cyan]💾 Exporting to {_format.ToUpper()}...[/]");

            switch (_format)
            {
                case "sqlite":
                    var sqliteExporter = new SqliteExporter(outputPath);
                    sqliteExporter.Export(library);
                    break;

                case "json":
                    var jsonExporter = new JsonExporter(outputPath);
                    jsonExporter.Export(library);
                    break;

                case "json-compact":
                    var jsonCompactExporter = new JsonExporter(outputPath);
                    jsonCompactExporter.ExportCompact(library);
                    break;

                default:
                    AnsiConsole.MarkupLine($"[red]❌ Format unknown: {_format}[/]");
                    return 1;
            }

            AnsiConsole.MarkupLine("[green]✅ Export completed![/]");
            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]❌ Error: {ex.Message}[/]");
            AnsiConsole.MarkupLine($"[dim]{ex.StackTrace}[/]");
            return 1;
        }
    }

    private string GenerateDefaultOutputPath(string libraryPath, string format)
    {
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd_HHmmss");
        var extension = format switch
        {
            "sqlite" => "db",
            _ => "json"
        };
        return Path.Combine(
            Path.GetDirectoryName(libraryPath) ?? ".",
            $"MusicLibrary_{timestamp}.{extension}"
        );
    }
}
