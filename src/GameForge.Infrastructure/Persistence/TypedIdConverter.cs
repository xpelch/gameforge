using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GameForge.Infrastructure.Persistence;

internal sealed class TypedIdConverter<TId>() : ValueConverter<TId, Guid>(ToGuid(), FromGuid())
    where TId : struct
{
    private const string ValuePropertyName = "Value";

    private static Expression<Func<TId, Guid>> ToGuid()
    {
        var typedId = Expression.Parameter(typeof(TId), "typedId");

        return Expression.Lambda<Func<TId, Guid>>(Expression.Property(typedId, ValuePropertyName), typedId);
    }

    private static Expression<Func<Guid, TId>> FromGuid()
    {
        var value = Expression.Parameter(typeof(Guid), "value");
        var constructor = typeof(TId).GetConstructor([typeof(Guid)])
            ?? throw new InvalidOperationException($"{typeof(TId).Name} needs a constructor taking its Guid value.");

        return Expression.Lambda<Func<Guid, TId>>(Expression.New(constructor, value), value);
    }
}
