namespace MusicParser.Services;

public sealed class MusicDbPathRewriteResult
{
    public int ExaminedUrlEntries { get; set; }
    public int MatchedPrefixEntries { get; set; }
    public int RewrittenEntries { get; set; }
    public int SkippedBecauseTargetTooLong { get; set; }
    public bool Applied { get; set; }
    public string? BackupPath { get; set; }
    public List<MusicDbPathRewriteChange> Changes { get; } = new();
}

public sealed class MusicDbPathRewriteChange
{
    public required string OldPath { get; init; }
    public required string NewPath { get; init; }
}
