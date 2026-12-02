using dotenv.net;
using Microsoft.Extensions.DependencyInjection;
using MusicParser;
using MusicParser.App.Commands;
using MusicParser.App.Infrastructure;
using Serilog;
using Serilog.Events;
using Spectre.Console;
using Spectre.Console.Cli;

// Charger les variables d'environnement depuis .env
DotEnv.Load(options: new DotEnvOptions(envFilePaths: new[] { ".env" }));

// Configuration de Serilog
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Spectre", LogEventLevel.Warning)
    .WriteTo.Console()
    .CreateLogger();

try
{
    AnsiConsole.Write(
        new FigletText("MusicParser")
            .Centered()
            .Color(Color.Blue));
    
    AnsiConsole.MarkupLine("[dim]Apple Music Library Parser[/]");
    AnsiConsole.WriteLine();

    // Configuration DI
    var services = new ServiceCollection();
    services.AddLogging(builder =>
    {
        builder.AddSerilog(Log.Logger);
    });
    services.AddMusicParser();

    // Configuration Spectre.Console.Cli
    var registrar = new TypeRegistrar(services);
    var app = new CommandApp(registrar);

    app.Configure(config =>
    {
        config.SetApplicationName("musicparser");
        
        // Commande info
        config.AddCommand<InfoCommand>("info")
            .WithDescription("Affiche les informations générales de la bibliothèque")
            .WithExample(new[] { "info" })
            .WithExample(new[] { "info", "/path/to/Library.musicdb" });
        
        // Commande stats
        config.AddCommand<StatsCommand>("stats")
            .WithDescription("Affiche les statistiques de la bibliothèque")
            .WithExample(new[] { "stats" })
            .WithExample(new[] { "stats", "/path/to/Library.musicdb" })
            .WithExample(new[] { "stats", "--top", "10" });
        
        // Commande ratings
        config.AddCommand<RatingsCommand>("ratings")
            .WithDescription("Affiche la distribution des ratings et des exemples de pistes")
            .WithExample(new[] { "ratings" })
            .WithExample(new[] { "ratings", "/path/to/Library.musicdb" })
            .WithExample(new[] { "ratings", "--count", "20" });
        
        // Commande compare
        config.AddCommand<CompareCommand>("compare")
            .WithDescription("Compare deux fichiers MusicDB déchiffrés")
            .WithExample(new[] { "compare", "file1.musicdb", "file2.musicdb" });
        
        // Commande likes
        config.AddCommand<LikesCommand>("likes")
            .WithDescription("Affiche les statistiques des j'aime/j'aime pas")
            .WithExample(new[] { "likes" })
            .WithExample(new[] { "likes", "/path/to/Library.musicdb" })
            .WithExample(new[] { "likes", "--examples", "20" });
        
        // Commande dump-offset (debug)
        config.AddCommand<DumpOffsetCommand>("dump-offset")
            .WithDescription("Dump le contenu déchiffré à un offset spécifique")
            .WithExample(new[] { "dump-offset", "file.musicdb", "0x2214" });
        
        // Commande search
        config.AddCommand<SearchCommand>("search")
            .WithDescription("Recherche une piste par titre")
            .WithExample(new[] { "search", "libraries-music-samples/Library.musicdb", "Bohemian" });

        config.AddCommand<QueryTrackCommand>("query-track")
            .WithDescription("Recherche des pistes par persistent ID ou texte (titre/artiste/album)")
            .WithExample(new[] { "query-track", "A8DC6C5A3576BA6C" })
            .WithExample(new[] { "query-track", "rush" })
            .WithExample(new[] { "query-track", "rush", "--file", "libraries-music-samples/Monterey/SmallerLibrary.musicdb", "--json" });

        config.AddCommand<QueryPlaylistCommand>("query-playlist")
            .WithDescription("Liste les playlists ou affiche le détail d'une playlist")
            .WithExample(new[] { "query-playlist" })
            .WithExample(new[] { "query-playlist", "Rush: Studio" })
            .WithExample(new[] { "query-playlist", "--file", "libraries-music-samples/Monterey/SmallerLibrary.musicdb", "--json" });

        config.AddCommand<ArtworkExportCommand>("artwork-export")
            .WithDescription("Exporte les jaquettes depuis les fichiers audio")
            .WithExample(new[] { "artwork-export", "--query", "rush", "--output-dir", "artworks-rush" })
            .WithExample(new[] { "artwork-export", "--artist", "Coldplay", "--max", "50" });

        config.AddCommand<ArtworkSetCommand>("artwork-set")
            .WithDescription("Ajoute/remplace les jaquettes dans les fichiers audio")
            .WithExample(new[] { "artwork-set", "cover.jpg", "--query", "rush", "--dry-run" })
            .WithExample(new[] { "artwork-set", "cover.jpg", "--artist", "Coldplay" });

        config.AddCommand<ArtworkRemoveCommand>("artwork-remove")
            .WithDescription("Supprime les jaquettes des fichiers audio")
            .WithExample(new[] { "artwork-remove", "--album", "Test Album", "--dry-run" })
            .WithExample(new[] { "artwork-remove", "--all", "--dry-run" });

        config.AddCommand<ArtworkMaterializeCommand>("artwork-materialize")
            .WithDescription("Extrait les jaquettes des .mp3 et crée un fichier d'illustration par dossier d'album")
            .WithExample(new[] { "artwork-materialize", "--artist", "Coldplay", "--dry-run" })
            .WithExample(new[] { "artwork-materialize", "--album", "Moving Pictures", "--name", "Folder", "--overwrite" });

        config.AddCommand<LibraryRewritePathsCommand>("library-rewrite-paths")
            .WithDescription("Réécrit les chemins de fichiers dans Library.musicdb par remplacement de préfixe")
            .WithExample(new[]
            {
                "library-rewrite-paths",
                "--file", "/Users/ben/Music/iTunes/Music Library.musiclibrary/Library.musicdb",
                "--from", "/Users/ben/Music/Music/Music/",
                "--to", "/Users/ben/Music/Music/"
            })
            .WithExample(new[]
            {
                "library-rewrite-paths",
                "--file", "/Users/ben/Music/iTunes/Music Library.musiclibrary/Library.musicdb",
                "--from", "/Users/ben/Music/Music/Music/",
                "--to", "/Users/ben/Music/Music/",
                "--apply"
            });

        // Commandes export
        config.AddCommand<ExportSqliteCommand>("export-sqlite")
            .WithDescription("Exporte la bibliothèque vers SQLite")
            .WithExample(new[] { "export-sqlite" })
            .WithExample(new[] { "export-sqlite", "/path/to/Library.musicdb", "/path/to/output.db" });

        config.AddCommand<ExportJsonCommand>("export-json")
            .WithDescription("Exporte la bibliothèque vers JSON")
            .WithExample(new[] { "export-json" })
            .WithExample(new[] { "export-json", "/path/to/Library.musicdb", "/path/to/output.json" });

        config.AddCommand<ExportJsonCompactCommand>("export-json-compact")
            .WithDescription("Exporte la bibliothèque vers JSON (format compact)")
            .WithExample(new[] { "export-json-compact" })
            .WithExample(new[] { "export-json-compact", "/path/to/Library.musicdb", "/path/to/output.json" });
    });

    return await app.RunAsync(args);
}
catch (Exception ex)
{
    Log.Fatal(ex, "Une erreur inattendue s'est produite");
    return 1;
}
finally
{
    Log.CloseAndFlush();
}
