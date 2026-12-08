using System.ComponentModel;
using OweMe.Shared.Abstractions.Kernel.Types;

namespace OweMe.Shared.Abstractions.Queries;

[TypeConverter(typeof(StringValueObjectConverter<SortDirection>))]
public class SortDirection : ValueObject
{
    public string Value { get; }

    public const string Asc = "ASC";
    public const string Desc = "DESC";
    public static readonly HashSet<string> AcceptedValues = [Asc, Desc];

    public SortDirection(string value)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!AcceptedValues.Contains(normalized))
            throw new ArgumentException("The provided value is not a valid sort direction.");

        Value = normalized;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public static implicit operator string(SortDirection direction) => direction.Value;

    public static explicit operator SortDirection(string value) => new(value);
}
