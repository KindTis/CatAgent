using System.IO;

namespace CatAgent.Overlay.Assets;

public static class SpriteAssetLocator
{
    public static string Resolve(string baseDirectory, string currentDirectory, int maxParentDepth = 8)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(currentDirectory);

        var candidates = new List<string>
        {
            Path.Combine(baseDirectory, "catimages"),
            Path.Combine(currentDirectory, "catimages"),
        };

        AddAncestorCandidates(candidates, baseDirectory, maxParentDepth);
        AddAncestorCandidates(candidates, currentDirectory, maxParentDepth);

        foreach (var candidate in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        return Path.Combine(baseDirectory, "catimages");
    }

    private static void AddAncestorCandidates(ICollection<string> output, string startDirectory, int maxParentDepth)
    {
        if (!Directory.Exists(startDirectory) || maxParentDepth < 0)
        {
            return;
        }

        var current = new DirectoryInfo(startDirectory);
        for (var depth = 0; depth < maxParentDepth && current.Parent is not null; depth++)
        {
            current = current.Parent;
            output.Add(Path.Combine(current.FullName, "catimages"));
        }
    }
}
