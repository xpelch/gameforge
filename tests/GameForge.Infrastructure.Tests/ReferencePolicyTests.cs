using System.Diagnostics;

namespace GameForge.Infrastructure.Tests;

public sealed class ReferencePolicyTests
{
    private const string HistoricalImage = "art-direction/watercolor-1996/references/historical/gen0-historical-01.webp";
    private const string HistoricalFolder = "art-direction/watercolor-1996/references/historical/";
    private const int GitSucceeded = 0;
    private const int CheckIgnoreNoMatch = 1;

    [Fact]
    public async Task GitCheckIgnore_HistoricalImage_IsIgnored()
    {
        var result = await RunGitAsync("check-ignore", HistoricalImage);

        Assert.Equal(GitSucceeded, result.ExitCode);
        Assert.Equal(HistoricalImage, result.Output.Trim());
    }

    [Fact]
    public async Task GitLsFiles_HistoricalFolder_TracksNothing()
    {
        var result = await RunGitAsync("ls-files", HistoricalFolder);

        Assert.Equal(GitSucceeded, result.ExitCode);
        Assert.Empty(result.Output.Trim());
    }

    private static async Task<GitResult> RunGitAsync(params string[] arguments)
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
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await Task.WhenAll(output, error);
        await process.WaitForExitAsync();

        if (process.ExitCode > CheckIgnoreNoMatch)
        {
            throw new InvalidOperationException(
                $"git {string.Join(' ', arguments)} failed with exit code {process.ExitCode}: {await error}");
        }

        return new GitResult(process.ExitCode, await output);
    }

    private sealed record GitResult(int ExitCode, string Output);
}
