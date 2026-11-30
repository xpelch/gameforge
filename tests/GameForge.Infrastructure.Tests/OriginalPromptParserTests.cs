using GameForge.Infrastructure.ArtDirection;

namespace GameForge.Infrastructure.Tests;

public sealed class OriginalPromptParserTests
{
    private const string PromptSection = "Original prompt";
    private const string RecordedSha256 = "3f54feb85ca6e12041f2d785f1094ac4bf87fec118259b58f6160f2e82142173";

    [Fact]
    public void Parse_WatercolorStyle_MatchesRecordedHash()
    {
        var markdown = File.ReadAllText(Path.Combine(RepositoryPaths.WatercolorDirectory, "style.md"));

        var prompt = OriginalPromptParser.Parse(markdown, PromptSection);

        Assert.Equal(RecordedSha256, prompt?.Sha256.Value);
    }

    [Fact]
    public void Parse_WatercolorStyle_FindsEverySectionAndOpening()
    {
        var markdown = File.ReadAllText(Path.Combine(RepositoryPaths.WatercolorDirectory, "style.md"));

        var prompt = OriginalPromptParser.Parse(markdown, PromptSection);

        Assert.NotNull(prompt);
        Assert.NotEmpty(prompt.Opening);
        Assert.Equal(
            [
                "Art direction",
                "Watercolor rendering",
                "Linework",
                "Character design",
                "Color and lighting",
                "Composition",
                "Final aesthetic",
                "Avoid",
            ],
            prompt.Sections.Select(section => section.Heading));
    }

    [Fact]
    public void Parse_CrlfLineEndings_HashesLikeLf()
    {
        const string markdown = "## Original prompt\n\n> Draw it.\n>\n> **Linework:** Thin ink.\n";

        var unix = OriginalPromptParser.Parse(markdown, PromptSection);
        var windows = OriginalPromptParser.Parse(markdown.Replace("\n", "\r\n", StringComparison.Ordinal), PromptSection);

        Assert.Equal(unix?.Sha256, windows?.Sha256);
    }

    [Fact]
    public void Parse_SectionWithoutBlockquote_ReturnsNull()
    {
        const string markdown = "## Original prompt\n\nPlain text only.\n\n## Next\n\n> Quoted elsewhere.\n";

        var prompt = OriginalPromptParser.Parse(markdown, PromptSection);

        Assert.Null(prompt);
    }
}
