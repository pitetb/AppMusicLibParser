namespace MusicParser.App.Infrastructure;

public static class LibraryPathResolver
{
    private static readonly string[] CandidatePaths =
    {
        "libraries-music-samples/Monterey/SmallerLibrary.musicdb",
        "libraries-music-samples/Sequoia/MiniLibraryV7.musicdb",
        "libraries-music-samples/Sequoia/MiniLibraryV6.musicdb",
        "libraries-music-samples/Sequoia/MiniLibraryV5.musicdb",
        "libraries-music-samples/Sequoia/MiniLibraryV4.musicdb",
    };

    public static string GetDefaultLibraryPath()
    {
        var roots = new[]
        {
            Directory.GetCurrentDirectory(),
            AppContext.BaseDirectory
        };

        foreach (var root in roots)
        {
            var repoRoot = FindRepositoryRoot(root);
            if (repoRoot is null)
            {
                continue;
            }

            var existingPath = CandidatePaths
                .Select(p => Path.Combine(repoRoot, p))
                .FirstOrDefault(File.Exists);

            if (existingPath is not null)
            {
                return existingPath;
            }
        }

        return CandidatePaths[0];
    }

    private static string? FindRepositoryRoot(string startPath)
    {
        var current = new DirectoryInfo(startPath);
        while (current is not null)
        {
            if (Directory.Exists(Path.Combine(current.FullName, "libraries-music-samples")))
            {
                return current.FullName;
            }
            current = current.Parent;
        }

        return null;
    }
}
