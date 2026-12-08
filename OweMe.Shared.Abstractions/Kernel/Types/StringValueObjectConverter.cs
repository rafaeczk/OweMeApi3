using System.ComponentModel;
using System.Globalization;

namespace OweMe.Shared.Abstractions.Kernel.Types;

public class StringValueObjectConverter<T> : TypeConverter where T : ValueObject
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        if (value is string str)
            return Activator.CreateInstance(typeof(T), str);

        return base.ConvertFrom(context, culture, value);
    }
}
