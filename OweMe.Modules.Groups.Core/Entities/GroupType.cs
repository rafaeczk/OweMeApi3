using System.ComponentModel;
using OweMe.Shared.Abstractions.Kernel.Types;

namespace OweMe.Modules.Groups.Core.Entities;

[TypeConverter(typeof(StringValueObjectConverter<GroupType>))]
internal class GroupType : ValueObject
{
    public string Value { get; }

    public const string Group = "GROUP";
    public const string Direct = "DIRECT";
    public static readonly HashSet<string> AcceptedValues = [Group, Direct];

    public GroupType(string value)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!AcceptedValues.Contains(normalized))
            throw new ArgumentException("The provided value is not a valid group type.");

        Value = normalized;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public static implicit operator string(GroupType type) => type.Value;

    public static explicit operator GroupType(string value) => new(value);
}
