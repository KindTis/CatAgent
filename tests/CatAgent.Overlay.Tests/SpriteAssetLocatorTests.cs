using CatAgent.Overlay.Assets;

namespace CatAgent.Overlay.Tests;

public class SpriteAssetLocatorTests
{
    [Fact]
    public void Resolve_WhenBaseDirectoryHasCatimages_ReturnsBaseCatimagesPath()
    {
        var root = CreateTempDirectory();
        try
        {
            var baseDirectory = Path.Combine(root, "bin");
            Directory.CreateDirectory(Path.Combine(baseDirectory, "catimages"));

            var resolved = SpriteAssetLocator.Resolve(baseDirectory, baseDirectory);

            Assert.Equal(Path.Combine(baseDirectory, "catimages"), resolved);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Resolve_WhenAncestorHasCatimages_ReturnsNearestAncestorCatimagesPath()
    {
        var root = CreateTempDirectory();
        try
        {
            var repoRoot = Path.Combine(root, "repo");
            var nested = Path.Combine(repoRoot, "src", "CatAgent.Overlay", "bin", "Debug");
            Directory.CreateDirectory(nested);
            Directory.CreateDirectory(Path.Combine(repoRoot, "catimages"));

            var resolved = SpriteAssetLocator.Resolve(nested, nested);

            Assert.Equal(Path.Combine(repoRoot, "catimages"), resolved);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Resolve_WhenNoCatimagesFound_ReturnsBaseDirectoryCatimagesPath()
    {
        var root = CreateTempDirectory();
        try
        {
            var baseDirectory = Path.Combine(root, "bin");
            Directory.CreateDirectory(baseDirectory);

            var resolved = SpriteAssetLocator.Resolve(baseDirectory, baseDirectory);

            Assert.Equal(Path.Combine(baseDirectory, "catimages"), resolved);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"catagent-overlay-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}
