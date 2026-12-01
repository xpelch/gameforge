namespace GameForge.Infrastructure.Tests;

internal static class RepositoryPaths
{
    private const string SolutionFileName = "GameForge.slnx";
    private const string StyleDirectory = "art-direction/watercolor-1996";

    public static string Root { get; } = FindRoot();

    public static string WatercolorDirectory => Path.Combine(Root, StyleDirectory);

    public static string CopyWatercolorTo(string destination)
    {
        foreach (var source in Directory.EnumerateFiles(WatercolorDirectory, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(destination, Path.GetRelativePath(WatercolorDirectory, source));
            Directory.CreateDirectory(Path.GetDirectoryName(target) ?? destination);
            File.Copy(source, target);
        }

        return destination;
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException($"No {SolutionFileName} above {AppContext.BaseDirectory}.");
    }
}

internal sealed class TemporaryDirectory : IDisposable
{
    public TemporaryDirectory()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gameforge-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Dispose()
    {
        Directory.Delete(Path, recursive: true);
    }
}
