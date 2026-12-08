using System.ComponentModel;
using OweMe.Shared.Abstractions.Kernel.Types;

namespace OweMe.Modules.Friends.Core.DTOs;

[TypeConverter(typeof(StringValueObjectConverter<FriendSortBy>))]
internal class FriendSortBy : ValueObject
{
    public string Value { get; }

    public const string DisplayName = "DISPLAY_NAME";
    public const string Email = "EMAIL";
    public const string FriendsSince = "FRIENDS_SINCE";
    public static readonly HashSet<string> AcceptedValues = [DisplayName, Email, FriendsSince];

    public FriendSortBy(string value)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!AcceptedValues.Contains(normalized))
            throw new ArgumentException("The provided value is not a valid friend sort field.");

        Value = normalized;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public static implicit operator string(FriendSortBy sortBy) => sortBy.Value;

    public static explicit operator FriendSortBy(string value) => new(value);
}
