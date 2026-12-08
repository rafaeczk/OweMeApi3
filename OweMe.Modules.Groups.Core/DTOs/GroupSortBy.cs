using System.ComponentModel;
using OweMe.Shared.Abstractions.Kernel.Types;

namespace OweMe.Modules.Groups.Core.DTOs;

[TypeConverter(typeof(StringValueObjectConverter<GroupSortBy>))]
internal class GroupSortBy : ValueObject
{
    public string Value { get; }

    public const string CreatedAt = "CREATED_AT";
    public const string Name = "NAME";
    public static readonly HashSet<string> AcceptedValues = [CreatedAt, Name];

    public GroupSortBy(string value)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!AcceptedValues.Contains(normalized))
            throw new ArgumentException("The provided value is not a valid group sort field.");

        Value = normalized;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public static implicit operator string(GroupSortBy sortBy) => sortBy.Value;

    public static explicit operator GroupSortBy(string value) => new(value);
}
