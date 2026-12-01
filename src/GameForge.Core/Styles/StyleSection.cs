namespace GameForge.Core.Styles;

public sealed record StyleSection
{
    private const string ListItemPrefix = "- ";

    public StyleSection(string heading, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(heading);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        Heading = heading;
        Text = text;
    }

    public string Heading { get; }

    public string Text { get; }

    public string ToPromptText()
    {
        var separator = Text.StartsWith(ListItemPrefix, StringComparison.Ordinal) ? "\n" : " ";
        return $"{Heading}:{separator}{Text}";
    }
}
