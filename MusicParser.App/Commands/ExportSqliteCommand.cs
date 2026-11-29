using System.ComponentModel;
using MusicParser.App.Infrastructure;
using MusicParser.Export;
using MusicParser.Services;
using Spectre.Console;
using Spectre.Console.Cli;

namespace MusicParser.App.Commands;

public class ExportSqliteSettings : CommandSettings
{
    [Description("Chemin vers le fichier Library.musicdb")]
    [CommandArgument(0, "[LIBRARY_PATH]")]
    public string? LibraryPath { get; set; }

    [Description("Chemin de sortie du fichier .db")]
    [CommandArgument(1, "[OUTPUT_PATH]")]
    public string? OutputPath { get; set; }
}

public class ExportSqliteCommand : Command<ExportSqliteSettings>
{
    private readonly IMusicLibraryService _musicService;

    public ExportSqliteCommand(IMusicLibraryService musicService)
    {
        _musicService = musicService;
    }

    public override int Execute(CommandContext context, ExportSqliteSettings settings, CancellationToken cancellationToken = default)
    {
        var libraryPath = settings.LibraryPath ?? LibraryPathResolver.GetDefaultLibraryPath();
        var outputPath = settings.OutputPath;

        if (!File.Exists(libraryPath))
        {
            AnsiConsole.MarkupLine($"[red]❌ Error: File not found: {libraryPath}[/]");
            return 1;
        }

        try
        {
            var command = new ExportCommand(_musicService, libraryPath, outputPath, "sqlite");
            return command.Execute();
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]❌ Error: {ex.Message}[/]");
            return 1;
        }
    }
}

public class ExportJsonSettings : CommandSettings
{
    [Description("Chemin vers le fichier Library.musicdb")]
    [CommandArgument(0, "[LIBRARY_PATH]")]
    public string? LibraryPath { get; set; }

    [Description("Chemin de sortie du fichier .json")]
    [CommandArgument(1, "[OUTPUT_PATH]")]
    public string? OutputPath { get; set; }
}

public class ExportJsonCommand : Command<ExportJsonSettings>
{
    private readonly IMusicLibraryService _musicService;

    public ExportJsonCommand(IMusicLibraryService musicService)
    {
        _musicService = musicService;
    }

    public override int Execute(CommandContext context, ExportJsonSettings settings, CancellationToken cancellationToken = default)
    {
        var libraryPath = settings.LibraryPath ?? LibraryPathResolver.GetDefaultLibraryPath();
        var outputPath = settings.OutputPath;

        if (!File.Exists(libraryPath))
        {
            AnsiConsole.MarkupLine($"[red]❌ Error: File not found: {libraryPath}[/]");
            return 1;
        }

        try
        {
            var command = new ExportCommand(_musicService, libraryPath, outputPath, "json");
            return command.Execute();
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]❌ Error: {ex.Message}[/]");
            return 1;
        }
    }
}

public class ExportJsonCompactSettings : CommandSettings
{
    [Description("Chemin vers le fichier Library.musicdb")]
    [CommandArgument(0, "[LIBRARY_PATH]")]
    public string? LibraryPath { get; set; }

    [Description("Chemin de sortie du fichier .json")]
    [CommandArgument(1, "[OUTPUT_PATH]")]
    public string? OutputPath { get; set; }
}

public class ExportJsonCompactCommand : Command<ExportJsonCompactSettings>
{
    private readonly IMusicLibraryService _musicService;

    public ExportJsonCompactCommand(IMusicLibraryService musicService)
    {
        _musicService = musicService;
    }

    public override int Execute(CommandContext context, ExportJsonCompactSettings settings, CancellationToken cancellationToken = default)
    {
        var libraryPath = settings.LibraryPath ?? LibraryPathResolver.GetDefaultLibraryPath();
        var outputPath = settings.OutputPath;

        if (!File.Exists(libraryPath))
        {
            AnsiConsole.MarkupLine($"[red]❌ Error: File not found: {libraryPath}[/]");
            return 1;
        }

        try
        {
            var command = new ExportCommand(_musicService, libraryPath, outputPath, "json-compact");
            return command.Execute();
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]❌ Error: {ex.Message}[/]");
            return 1;
        }
    }
}

