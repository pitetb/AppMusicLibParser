using System.ComponentModel;
using MusicParser.Services;
using Spectre.Console;
using Spectre.Console.Cli;

namespace MusicParser.App.Commands;

public class LibraryRewritePathsCommand : Command<LibraryRewritePathsCommand.Settings>
{
    private readonly IMusicDbEditService _editService;

    public LibraryRewritePathsCommand(IMusicDbEditService editService)
    {
        _editService = editService;
    }

    public class Settings : CommandSettings
    {
        [CommandOption("--file <FILE>")]
        [Description("Chemin vers le fichier Library.musicdb")]
        public string FilePath { get; set; } = string.Empty;

        [CommandOption("--from <PREFIX>")]
        [Description("Préfixe de chemin à remplacer (ex: /Users/ben/Music/Music/Music/)")]
        public string FromPrefix { get; set; } = string.Empty;

        [CommandOption("--to <PREFIX>")]
        [Description("Nouveau préfixe de chemin (ex: /Users/ben/Music/Music/)")]
        public string ToPrefix { get; set; } = string.Empty;

        [CommandOption("--apply")]
        [Description("Applique la réécriture sur le fichier (sinon dry-run)")]
        public bool ApplyChanges { get; set; }

        [CommandOption("--no-backup")]
        [Description("Désactive la création d'une sauvegarde avant écriture")]
        public bool NoBackup { get; set; }
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.FilePath) ||
            string.IsNullOrWhiteSpace(settings.FromPrefix) ||
            string.IsNullOrWhiteSpace(settings.ToPrefix))
        {
            AnsiConsole.MarkupLine("[red]❌ Les options --file, --from et --to sont obligatoires.[/]");
            return 1;
        }

        try
        {
            var result = _editService.RewriteTrackFilePathPrefix(
                settings.FilePath,
                settings.FromPrefix,
                settings.ToPrefix,
                settings.ApplyChanges,
                createBackup: !settings.NoBackup);

            var mode = settings.ApplyChanges ? "[yellow]APPLY[/]" : "[blue]DRY-RUN[/]";
            AnsiConsole.MarkupLine($"Mode: {mode}");
            AnsiConsole.MarkupLine($"Entrées URL examinées: [green]{result.ExaminedUrlEntries}[/]");
            AnsiConsole.MarkupLine($"Entrées matchées: [green]{result.MatchedPrefixEntries}[/]");
            AnsiConsole.MarkupLine($"Entrées réécrites: [green]{result.RewrittenEntries}[/]");
            AnsiConsole.MarkupLine($"Ignorées (nouveau chemin plus long): [yellow]{result.SkippedBecauseTargetTooLong}[/]");

            if (result.Applied)
            {
                AnsiConsole.MarkupLine("[green]✅ Fichier Library.musicdb mis à jour.[/]");
                if (!string.IsNullOrWhiteSpace(result.BackupPath))
                {
                    AnsiConsole.MarkupLine($"Sauvegarde: [dim]{result.BackupPath}[/]");
                }
            }

            if (result.Changes.Count > 0)
            {
                AnsiConsole.WriteLine();
                AnsiConsole.MarkupLine("[bold]Exemples de changements:[/]");
                foreach (var change in result.Changes.Take(10))
                {
                    AnsiConsole.MarkupLine($"- [dim]{Markup.Escape(change.OldPath)}[/]");
                    AnsiConsole.MarkupLine($"  -> [green]{Markup.Escape(change.NewPath)}[/]");
                }
            }

            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]❌ Erreur: {Markup.Escape(ex.Message)}[/]");
            return 1;
        }
    }
}
