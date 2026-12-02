namespace MusicParser.Services;

public interface IMusicDbEditService
{
    MusicDbPathRewriteResult RewriteTrackFilePathPrefix(
        string libraryPath,
        string fromPrefix,
        string toPrefix,
        bool applyChanges,
        bool createBackup);
}
