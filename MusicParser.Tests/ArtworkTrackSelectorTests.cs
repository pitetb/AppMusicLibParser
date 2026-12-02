using MusicParser.App.Infrastructure;
using MusicParser.Models;

namespace MusicParser.Tests;

public class ArtworkTrackSelectorTests
{
    [Fact]
    public void HasAnyFilter_ShouldDetectConfiguredFilter()
    {
        Assert.False(ArtworkTrackSelector.HasAnyFilter(new ArtworkSelectionCriteria()));
        Assert.True(ArtworkTrackSelector.HasAnyFilter(new ArtworkSelectionCriteria { Artist = "Rush" }));
    }

    [Fact]
    public void FilterTracks_ShouldApplyCombinedCriteria()
    {
        var tracks = new List<MusicTrack>
        {
            new() { PersistentId = "AAA", Title = "Tom Sawyer", Artist = "Rush", Album = "Moving Pictures" },
            new() { PersistentId = "BBB", Title = "Clocks", Artist = "Coldplay", Album = "A Rush of Blood to the Head" },
            new() { PersistentId = "CCC", Title = "YYZ", Artist = "Rush", Album = "Moving Pictures" }
        };

        var criteria = new ArtworkSelectionCriteria
        {
            Artist = "rush",
            Album = "moving"
        };

        var result = ArtworkTrackSelector.FilterTracks(tracks, criteria);
        Assert.Equal(2, result.Count);
        Assert.All(result, t => Assert.Contains("Rush", t.Artist!, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ResolveTracksWithExistingLocalFiles_ShouldKeepOnePerPath()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"musicparser-artwork-test-{Guid.NewGuid():N}.mp3");
        try
        {
            File.WriteAllBytes(tempFile, new byte[] { 0x00 });
            var tracks = new List<MusicTrack>
            {
                new() { PersistentId = "A", FilePath = tempFile },
                new() { PersistentId = "B", FilePath = tempFile },
                new() { PersistentId = "C", FilePath = "/path/does/not/exist.mp3" }
            };

            var resolved = ArtworkTrackSelector.ResolveTracksWithExistingLocalFiles(tracks);
            Assert.Single(resolved);
            Assert.Equal("A", resolved[0].PersistentId);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [Fact]
    public void IsMp3FilePath_ShouldOnlyMatchExistingMp3Files()
    {
        var tempMp3 = Path.Combine(Path.GetTempPath(), $"musicparser-artwork-test-{Guid.NewGuid():N}.mp3");
        var tempM4a = Path.Combine(Path.GetTempPath(), $"musicparser-artwork-test-{Guid.NewGuid():N}.m4a");
        try
        {
            File.WriteAllBytes(tempMp3, new byte[] { 0x00 });
            File.WriteAllBytes(tempM4a, new byte[] { 0x00 });

            Assert.True(ArtworkEditor.IsMp3FilePath(tempMp3));
            Assert.False(ArtworkEditor.IsMp3FilePath(tempM4a));
            Assert.False(ArtworkEditor.IsMp3FilePath("/path/does/not/exist.mp3"));
        }
        finally
        {
            if (File.Exists(tempMp3))
            {
                File.Delete(tempMp3);
            }

            if (File.Exists(tempM4a))
            {
                File.Delete(tempM4a);
            }
        }
    }
}
