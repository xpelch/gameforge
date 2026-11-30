using System.Diagnostics;

namespace GameForge.Infrastructure.Tests;

public sealed class ReferencePolicyTests
{
    private const string HistoricalImage = "art-direction/watercolor-1996/references/historical/gen0-historical-01.webp";
    private const string HistoricalFolder = "art-direction/watercolor-1996/references/historical/";

    [Fact]
    public async Task GitCheckIgnore_HistoricalImage_IsIgnored()
    {
        var output = await RunGitAsync("check-ignore", HistoricalImage);

        Assert.Equal(HistoricalImage, output.Trim());
    }

    [Fact]
    public async Task GitLsFiles_HistoricalFolder_TracksNothing()
    {
        var output = await RunGitAsync("ls-files", HistoricalFolder);

        Assert.Empty(output.Trim());
    }

    private static async Task<string> RunGitAsync(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("git")
        {
            WorkingDirectory = RepositoryPaths.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("git could not be started.");
        var output = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        return output;
    }
}
