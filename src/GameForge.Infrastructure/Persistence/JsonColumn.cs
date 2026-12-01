using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameForge.Infrastructure.Persistence;

internal static class JsonColumn
{
    private const string ColumnType = "jsonb";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static PropertyBuilder<TValue> StoredAsJson<TValue>(this PropertyBuilder<TValue> property)
        where TValue : class
    {
        var comparer = new ValueComparer<TValue>(
            (left, right) => Serialize(left) == Serialize(right),
            value => Serialize(value).GetHashCode(StringComparison.Ordinal),
            value => Deserialize<TValue>(Serialize(value)));

        property
            .HasConversion(
                value => Serialize(value),
                json => Deserialize<TValue>(json),
                comparer)
            .HasColumnType(ColumnType);

        return property;
    }

    private static string Serialize<TValue>(TValue? value) =>
        JsonSerializer.Serialize(value, SerializerOptions);

    private static TValue Deserialize<TValue>(string json) =>
        JsonSerializer.Deserialize<TValue>(json, SerializerOptions)
        ?? throw new JsonException($"Column holds null where {typeof(TValue).Name} is required.");
}
