using System.Text.RegularExpressions;
using GameForge.Core.Common;
using GameForge.Core.Styles;

namespace GameForge.Infrastructure.ArtDirection;

public sealed record OriginalPrompt(
    string Text,
    string Opening,
    IReadOnlyList<StyleSection> Sections)
{
    public Sha256Hash Sha256 => Sha256Hash.OfText(Text);

    public StyleSection? FindSection(string heading) =>
        Sections.SingleOrDefault(section => string.Equals(section.Heading, heading, StringComparison.OrdinalIgnoreCase));
}

public static partial class OriginalPromptParser
{
    public const string OpeningName = "Opening";

    private const string QuoteMarker = ">";
    private const string QuoteMarkerWithSpace = "> ";
    private const string SectionHeadingPrefix = "## ";

    public static OriginalPrompt? Parse(string markdown, string sectionName)
    {
        var text = ExtractBlockquote(markdown, sectionName);

        if (text is null)
        {
            return null;
        }

        var (opening, sections) = SplitSections(text);
        return new OriginalPrompt(text, opening, sections);
    }

    private static string? ExtractBlockquote(string markdown, string sectionName)
    {
        var lines = markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var start = Array.IndexOf(lines, SectionHeadingPrefix + sectionName);

        if (start < 0)
        {
            return null;
        }

        var quoted = lines
            .Skip(start + 1)
            .TakeWhile(line => !line.StartsWith(SectionHeadingPrefix, StringComparison.Ordinal))
            .SkipWhile(line => !line.StartsWith(QuoteMarker, StringComparison.Ordinal))
            .TakeWhile(line => line.StartsWith(QuoteMarker, StringComparison.Ordinal))
            .Select(StripQuoteMarker)
            .ToList();

        var text = string.Join('\n', quoted).Trim();
        return text.Length == 0 ? null : text;
    }

    private static string StripQuoteMarker(string line) =>
        line.StartsWith(QuoteMarkerWithSpace, StringComparison.Ordinal)
            ? line[QuoteMarkerWithSpace.Length..]
            : line[QuoteMarker.Length..];

    private static (string Opening, IReadOnlyList<StyleSection> Sections) SplitSections(string text)
    {
        var openingLines = new List<string>();
        var sections = new List<StyleSection>();
        string? heading = null;
        var bodyLines = new List<string>();

        foreach (var line in text.Split('\n'))
        {
            var match = SectionHeading().Match(line);

            if (!match.Success)
            {
                (heading is null ? openingLines : bodyLines).Add(line);
                continue;
            }

            AddSection(sections, heading, bodyLines);
            heading = match.Groups["heading"].Value;
            bodyLines = [match.Groups["rest"].Value];
        }

        AddSection(sections, heading, bodyLines);
        return (string.Join('\n', openingLines).Trim(), sections);
    }

    private static void AddSection(List<StyleSection> sections, string? heading, List<string> bodyLines)
    {
        var body = string.Join('\n', bodyLines).Trim();

        if (heading is null || body.Length == 0)
        {
            return;
        }

        sections.Add(new StyleSection(heading, body));
    }

    [GeneratedRegex(@"^\*\*(?<heading>[^*]+):\*\* ?(?<rest>.*)$")]
    private static partial Regex SectionHeading();
}
