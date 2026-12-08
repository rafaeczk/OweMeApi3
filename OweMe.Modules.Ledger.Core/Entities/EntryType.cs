using System.ComponentModel;
using OweMe.Shared.Abstractions.Kernel.Types;

namespace OweMe.Modules.Ledger.Core.Entities;

[TypeConverter(typeof(StringValueObjectConverter<EntryType>))]
internal class EntryType : ValueObject
{
    public string Value { get; }

    public const string Expense = "EXPENSE";
    public const string Settlement = "SETTLEMENT";
    public static readonly HashSet<string> AcceptedValues = [Expense, Settlement];

    public EntryType(string value)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!AcceptedValues.Contains(normalized))
            throw new ArgumentException("The provided value is not a valid entry type.");

        Value = normalized;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public static implicit operator string(EntryType type) => type.Value;

    public static explicit operator EntryType(string value) => new(value);
}
