using System.Security.Cryptography;
using System.Text;

namespace GameForge.Core.Common;

public sealed record Sha256Hash
{
    private const int HexLength = 64;

    public Sha256Hash(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        if (value.Length != HexLength || !value.All(char.IsAsciiHexDigitLower))
        {
            throw new ArgumentException(
                $"'{value}' is not a SHA-256 digest: {HexLength} lowercase hexadecimal characters.",
                nameof(value));
        }

        Value = value;
    }

    public string Value { get; }

    public static Sha256Hash Of(ReadOnlySpan<byte> content) =>
        new(Convert.ToHexStringLower(SHA256.HashData(content)));

    public static Sha256Hash OfText(string text) =>
        Of(Encoding.UTF8.GetBytes(text));

    public override string ToString() => Value;
}
