using System.ComponentModel;
using MusicParser.App.Infrastructure;
using MusicParser.Services;
using Spectre.Console;
using Spectre.Console.Cli;

namespace MusicParser.App.Commands;

public abstract class ArtworkBaseSettings : CommandSettings
{
    [Description("Chemin vers le fichier Library.musicdb")]
    [CommandOption("-f|--file <FILE>")]
    public string? LibraryPath { get; set; }

    [Description("Filtre texte global (titre/artiste/album/id)")]
    [CommandOption("-q|--query <QUERY>")]
    public string? Query { get; set; }

    [Description("Filtre artiste")]
    [CommandOption("--artist <ARTIST>")]
    public string? Artist { get; set; }

    [Description("Filtre album")]
    [CommandOption("--album <ALBUM>")]
    public string? Album { get; set; }

    [Description("Filtre exact persistent ID piste")]
    [CommandOption("--track-id <PERSISTENT_ID>")]
    public string? TrackPersistentId { get; set; }
}

public class ArtworkExportSettings : ArtworkBaseSettings
{
    [Description("Dossier de sortie des jaquettes exportées")]
    [CommandOption("-o|--output-dir <DIR>")]
    public string OutputDirectory { get; set; } = "artworks-export";

    [Description("Nombre maximum de fichiers à exporter")]
    [CommandOption("--max <COUNT>")]
    public int MaxExports { get; set; } = 200;
}

public class ArtworkSetSettings : ArtworkBaseSettings
{
    [Description("Chemin du fichier image (jpg/png/webp)")]
    [CommandArgument(0, "<IMAGE_PATH>")]
    public string ImagePath { get; set; } = "";

    [Description("Dry-run: simule sans écrire")]
    [CommandOption("--dry-run")]
    public bool DryRun { get; set; }

    [Description("Appliquer à toute la bibliothèque (sans filtre)")]
    [CommandOption("--all")]
    public bool All { get; set; }
}

public class ArtworkRemoveSettings : ArtworkBaseSettings
{
    [Description("Dry-run: simule sans écrire")]
    [CommandOption("--dry-run")]
    public bool DryRun { get; set; }

    [Description("Appliquer à toute la bibliothèque (sans filtre)")]
    [CommandOption("--all")]
    public bool All { get; set; }
}

public class ArtworkMaterializeSettings : ArtworkBaseSettings
{
    [Description("Nom de base du fichier d'illustration créé dans chaque dossier d'album")]
    [CommandOption("--name <BASENAME>")]
    public string OutputBaseName { get; set; } = "Folder";

    [Description("Remplacer un fichier d'illustration existant")]
    [CommandOption("--overwrite")]
    public bool Overwrite { get; set; }

    [Description("Dry-run: simule sans écrire")]
    [CommandOption("--dry-run")]
    public bool DryRun { get; set; }

    [Description("Appliquer à toute la bibliothèque (sans filtre)")]
    [CommandOption("--all")]
    public bool All { get; set; }
}

public class ArtworkExportCommand : Command<ArtworkExportSettings>
{
    private readonly IMusicLibraryService _musicService;

    public ArtworkExportCommand(IMusicLibraryService musicService)
    {
        _musicService = musicService;
    }

    public override int Execute(CommandContext context, ArtworkExportSettings settings, CancellationToken cancellationToken)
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
            var criteria = new ArtworkSelectionCriteria
            {
                Query = settings.Query,
                Artist = settings.Artist,
                Album = settings.Album,
                PersistentId = settings.TrackPersistentId
            };

            var selectedTracks = ArtworkTrackSelector.FilterTracks(library.Tracks, criteria);
            var summary = ArtworkEditor.ExportArtworks(
                selectedTracks,
                settings.OutputDirectory,
                settings.MaxExports <= 0 ? 1 : settings.MaxExports);

            ShowSummary("Export jaquettes", summary);
            AnsiConsole.MarkupLine($"[green]📁 Dossier de sortie:[/] {Path.GetFullPath(settings.OutputDirectory)}");
            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]❌ Erreur: {ex.Message}[/]");
            return 1;
        }
    }

    private static void ShowSummary(string title, ArtworkEditSummary summary)
    {
        var table = new Table().Border(TableBorder.Rounded).Title($"[bold]{title}[/]")
            .AddColumn("Mesure")
            .AddColumn("Valeur");

        table.AddRow("Tracks candidates", summary.CandidateTracks.ToString("N0"));
        table.AddRow("Fichiers uniques", summary.UniqueFiles.ToString("N0"));
        table.AddRow("Fichiers traités", summary.ProcessedFiles.ToString("N0"));
        table.AddRow("Fichiers ignorés", summary.SkippedFiles.ToString("N0"));
        table.AddRow("Erreurs", summary.FailedFiles.ToString("N0"));
        AnsiConsole.Write(table);

        foreach (var err in summary.Errors.Take(10))
        {
            AnsiConsole.MarkupLine($"[red]- {Markup.Escape(err)}[/]");
        }
    }
}

public class ArtworkSetCommand : Command<ArtworkSetSettings>
{
    private readonly IMusicLibraryService _musicService;

    public ArtworkSetCommand(IMusicLibraryService musicService)
    {
        _musicService = musicService;
    }

    public override int Execute(CommandContext context, ArtworkSetSettings settings, CancellationToken cancellationToken)
    {
        try
        {
            if (!File.Exists(settings.ImagePath))
            {
                AnsiConsole.MarkupLine($"[red]❌ Image introuvable: {settings.ImagePath}[/]");
                return 1;
            }

            var libraryPath = settings.LibraryPath ?? LibraryPathResolver.GetDefaultLibraryPath();
            if (!File.Exists(libraryPath))
            {
                AnsiConsole.MarkupLine($"[red]❌ Fichier introuvable: {libraryPath}[/]");
                return 1;
            }

            var criteria = new ArtworkSelectionCriteria
            {
                Query = settings.Query,
                Artist = settings.Artist,
                Album = settings.Album,
                PersistentId = settings.TrackPersistentId
            };

            if (!settings.All && !ArtworkTrackSelector.HasAnyFilter(criteria))
            {
                AnsiConsole.MarkupLine("[red]❌ Refusé: utilisez un filtre (--query/--artist/--album/--track-id) ou --all[/]");
                return 1;
            }

            var library = _musicService.ParseLibrary(libraryPath);
            var selectedTracks = ArtworkTrackSelector.FilterTracks(library.Tracks, criteria);
            var summary = ArtworkEditor.SetArtwork(selectedTracks, settings.ImagePath, settings.DryRun);
            ShowSummary(settings.DryRun ? "Set jaquette (dry-run)" : "Set jaquette", summary);
            return summary.FailedFiles > 0 ? 1 : 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]❌ Erreur: {ex.Message}[/]");
            return 1;
        }
    }

    private static void ShowSummary(string title, ArtworkEditSummary summary)
    {
        var table = new Table().Border(TableBorder.Rounded).Title($"[bold]{title}[/]")
            .AddColumn("Mesure")
            .AddColumn("Valeur");

        table.AddRow("Tracks candidates", summary.CandidateTracks.ToString("N0"));
        table.AddRow("Fichiers uniques", summary.UniqueFiles.ToString("N0"));
        table.AddRow("Fichiers traités", summary.ProcessedFiles.ToString("N0"));
        table.AddRow("Fichiers ignorés", summary.SkippedFiles.ToString("N0"));
        table.AddRow("Erreurs", summary.FailedFiles.ToString("N0"));
        AnsiConsole.Write(table);

        foreach (var err in summary.Errors.Take(10))
        {
            AnsiConsole.MarkupLine($"[red]- {Markup.Escape(err)}[/]");
        }
    }
}

public class ArtworkRemoveCommand : Command<ArtworkRemoveSettings>
{
    private readonly IMusicLibraryService _musicService;

    public ArtworkRemoveCommand(IMusicLibraryService musicService)
    {
        _musicService = musicService;
    }

    public override int Execute(CommandContext context, ArtworkRemoveSettings settings, CancellationToken cancellationToken)
    {
        try
        {
            var libraryPath = settings.LibraryPath ?? LibraryPathResolver.GetDefaultLibraryPath();
            if (!File.Exists(libraryPath))
            {
                AnsiConsole.MarkupLine($"[red]❌ Fichier introuvable: {libraryPath}[/]");
                return 1;
            }

            var criteria = new ArtworkSelectionCriteria
            {
                Query = settings.Query,
                Artist = settings.Artist,
                Album = settings.Album,
                PersistentId = settings.TrackPersistentId
            };

            if (!settings.All && !ArtworkTrackSelector.HasAnyFilter(criteria))
            {
                AnsiConsole.MarkupLine("[red]❌ Refusé: utilisez un filtre (--query/--artist/--album/--track-id) ou --all[/]");
                return 1;
            }

            var library = _musicService.ParseLibrary(libraryPath);
            var selectedTracks = ArtworkTrackSelector.FilterTracks(library.Tracks, criteria);
            var summary = ArtworkEditor.RemoveArtwork(selectedTracks, settings.DryRun);
            ShowSummary(settings.DryRun ? "Remove jaquette (dry-run)" : "Remove jaquette", summary);
            return summary.FailedFiles > 0 ? 1 : 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]❌ Erreur: {ex.Message}[/]");
            return 1;
        }
    }

    private static void ShowSummary(string title, ArtworkEditSummary summary)
    {
        var table = new Table().Border(TableBorder.Rounded).Title($"[bold]{title}[/]")
            .AddColumn("Mesure")
            .AddColumn("Valeur");

        table.AddRow("Tracks candidates", summary.CandidateTracks.ToString("N0"));
        table.AddRow("Fichiers uniques", summary.UniqueFiles.ToString("N0"));
        table.AddRow("Fichiers traités", summary.ProcessedFiles.ToString("N0"));
        table.AddRow("Fichiers ignorés", summary.SkippedFiles.ToString("N0"));
        table.AddRow("Erreurs", summary.FailedFiles.ToString("N0"));
        AnsiConsole.Write(table);

        foreach (var err in summary.Errors.Take(10))
        {
            AnsiConsole.MarkupLine($"[red]- {Markup.Escape(err)}[/]");
        }
    }
}

public class ArtworkMaterializeCommand : Command<ArtworkMaterializeSettings>
{
    private readonly IMusicLibraryService _musicService;

    public ArtworkMaterializeCommand(IMusicLibraryService musicService)
    {
        _musicService = musicService;
    }

    public override int Execute(CommandContext context, ArtworkMaterializeSettings settings, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(settings.OutputBaseName))
            {
                AnsiConsole.MarkupLine("[red]❌ --name ne peut pas être vide[/]");
                return 1;
            }

            var libraryPath = settings.LibraryPath ?? LibraryPathResolver.GetDefaultLibraryPath();
            if (!File.Exists(libraryPath))
            {
                AnsiConsole.MarkupLine($"[red]❌ Fichier introuvable: {libraryPath}[/]");
                return 1;
            }

            var criteria = new ArtworkSelectionCriteria
            {
                Query = settings.Query,
                Artist = settings.Artist,
                Album = settings.Album,
                PersistentId = settings.TrackPersistentId
            };

            if (!settings.All && !ArtworkTrackSelector.HasAnyFilter(criteria))
            {
                AnsiConsole.MarkupLine("[red]❌ Refusé: utilisez un filtre (--query/--artist/--album/--track-id) ou --all[/]");
                return 1;
            }

            var library = _musicService.ParseLibrary(libraryPath);
            var selectedTracks = ArtworkTrackSelector.FilterTracks(library.Tracks, criteria);

            var summary = ArtworkEditor.MaterializeLibraryArtworkFiles(
                selectedTracks,
                settings.OutputBaseName.Trim(),
                settings.Overwrite,
                settings.DryRun);

            ShowSummary(
                settings.DryRun ? "Materialize artwork (dry-run)" : "Materialize artwork",
                summary);
            return summary.FailedFiles > 0 ? 1 : 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]❌ Erreur: {ex.Message}[/]");
            return 1;
        }
    }

    private static void ShowSummary(string title, ArtworkEditSummary summary)
    {
        var table = new Table().Border(TableBorder.Rounded).Title($"[bold]{title}[/]")
            .AddColumn("Mesure")
            .AddColumn("Valeur");

        table.AddRow("Tracks candidates (.mp3)", summary.CandidateTracks.ToString("N0"));
        table.AddRow("Dossiers albums ciblés", summary.UniqueFiles.ToString("N0"));
        table.AddRow("Illustrations créées", summary.ProcessedFiles.ToString("N0"));
        table.AddRow("Dossiers ignorés", summary.SkippedFiles.ToString("N0"));
        table.AddRow("Erreurs", summary.FailedFiles.ToString("N0"));
        AnsiConsole.Write(table);

        foreach (var err in summary.Errors.Take(10))
        {
            AnsiConsole.MarkupLine($"[red]- {Markup.Escape(err)}[/]");
        }
    }
}
