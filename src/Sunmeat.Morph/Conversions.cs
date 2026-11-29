using System.Collections.Concurrent;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Text;

namespace Sunmeat.Morph;

internal static class Conversions
{
    private static readonly HashSet<Type> NumericTypes =
    [
        typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong),
        typeof(nint), typeof(nuint), typeof(Int128), typeof(UInt128), typeof(BigInteger), typeof(decimal),
        typeof(Half), typeof(float), typeof(double)
    ];

    private static readonly ConcurrentDictionary<(Type From, Type To), Func<object, bool, object>> NumericMap = new();
    private static readonly ConcurrentDictionary<Type, Func<string, CultureInfo, object>> NumericParse = new();
    private static readonly MethodInfo NumericMethod = typeof(Conversions).GetMethod(nameof(CheckedNumber), BindingFlags.Static | BindingFlags.NonPublic)!;
    private static readonly MethodInfo ParseMethod = typeof(Conversions).GetMethod(nameof(ParseNumber), BindingFlags.Static | BindingFlags.NonPublic)!;

    public static bool IsNumber(Type type) => NumericTypes.Contains(type);

    public static bool IsScalar(Type type) => type.IsEnum || IsNumber(type) || type == typeof(string) ||
        type == typeof(bool) || type == typeof(char) || type == typeof(Guid) || type == typeof(Uri) || type == typeof(Version) ||
        type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(DateOnly) ||
        type == typeof(TimeOnly) || type == typeof(TimeSpan) || type == typeof(Rune);

    public static bool CanTry(Type source, Type target, MorphOptions options)
    {
        source = Unwrap(source);
        target = Unwrap(target);
        if (target.IsAssignableFrom(source) || options.Converters.Any(item => item.CanConvert(source, target)))
            return true;
        if (options.ConversionPolicy == MorphConversionPolicy.Strict)
            return false;
        return IsNumber(source) && IsNumber(target) || IsScalar(source) && target == typeof(string) ||
            source == typeof(string) && IsScalar(target) ||
            (source.IsEnum || IsNumber(source)) && (target.IsEnum || IsNumber(target)) && (target.IsEnum || source.IsEnum) ||
            source == typeof(DateTime) && target == typeof(DateOnly);
    }

    public static bool TryBuiltIn(object input, Type target, MorphOptions options, out object? value)
    {
        var from = input.GetType();
        target = Unwrap(target);
        if (target.IsInstanceOfType(input) && IsScalar(from))
        {
            value = input;
            return true;
        }
        value = null;
        if (options.ConversionPolicy == MorphConversionPolicy.Strict)
            return false;

        if (input is string text && IsScalar(target))
        {
            value = Parse(text, target, options.Culture);
            return true;
        }
        if (target == typeof(string) && IsScalar(from))
        {
            value = input switch
            {
                DateTime date => date.ToString("O", options.Culture),
                DateTimeOffset date => date.ToString("O", options.Culture),
                DateOnly date => date.ToString("O", options.Culture),
                TimeOnly time => time.ToString("O", options.Culture),
                IFormattable formattable => formattable.ToString(null, options.Culture),
                _ => input.ToString()
            };
            return true;
        }

        if (input is DateTime dateTime && target == typeof(DateOnly))
        {
            if (options.ConversionPolicy == MorphConversionPolicy.Safe && dateTime.TimeOfDay != TimeSpan.Zero)
                throw new ArithmeticException();
            value = DateOnly.FromDateTime(dateTime);
            return true;
        }

        if (from.IsEnum && (target.IsEnum || IsNumber(target)))
        {
            from = Enum.GetUnderlyingType(from);
            input = System.Convert.ChangeType(input, from, CultureInfo.InvariantCulture);
        }
        if (target.IsEnum && IsNumber(from))
        {
            var backing = Enum.GetUnderlyingType(target);
            if (options.ConversionPolicy != MorphConversionPolicy.Permissive && !IsIntegerType(from))
                throw new ArithmeticException();
            var underlying = Numeric(from, backing)(input, true);
            value = Enum.ToObject(target, underlying);
            if (!Enum.IsDefined(target, value))
                throw new FormatException();
            return true;
        }
        if (IsNumber(from) && IsNumber(target))
        {
            value = Numeric(from, target)(input, options.ConversionPolicy != MorphConversionPolicy.Permissive);
            return true;
        }
        return false;
    }

    private static Func<object, bool, object> Numeric(Type source, Type target) => NumericMap.GetOrAdd((source, target), pair =>
        NumericMethod.MakeGenericMethod(pair.From, pair.To).CreateDelegate<Func<object, bool, object>>());

    private static object CheckedNumber<TSource, TTarget>(object source, bool exact)
        where TSource : INumberBase<TSource>
        where TTarget : INumberBase<TTarget>
    {
        var input = (TSource)source;
        if (!TSource.IsFinite(input))
            throw new ArithmeticException();
        // BigInteger's checked conversion to binary floating points may produce infinity.
        var converted = TTarget.CreateChecked(input);
        if (!TTarget.IsFinite(converted) || exact && !TSource.CreateChecked(converted).Equals(input))
            throw new ArithmeticException();
        return converted;
    }

    public static object Parse(string text, Type target, CultureInfo culture)
    {
        if (text.Length > 4096)
            throw new FormatException();
        if (IsNumber(target))
            return NumericParse.GetOrAdd(target, type => ParseMethod.MakeGenericMethod(type)
                .CreateDelegate<Func<string, CultureInfo, object>>())(text, culture);
        if (target.IsEnum && Enum.TryParse(target, text, ignoreCase: true, out var enumeration) && Enum.IsDefined(target, enumeration))
            return enumeration!;
        if (target == typeof(bool) && bool.TryParse(text, out var truth)) return truth;
        if (target == typeof(char) && char.TryParse(text, out var character)) return character;
        if (target == typeof(Rune) && Rune.TryGetRuneAt(text, 0, out var rune) && rune.Utf16SequenceLength == text.Length) return rune;
        if (target == typeof(Guid) && Guid.TryParse(text, out var guid)) return guid;
        if (target == typeof(Uri) && Uri.TryCreate(text, UriKind.RelativeOrAbsolute, out var uri)) return uri;
        if (target == typeof(Version) && Version.TryParse(text, out var version)) return version;
        if (target == typeof(DateOnly) && DateOnly.TryParse(text, culture, DateTimeStyles.None, out var day)) return day;
        if (target == typeof(TimeOnly) && TimeOnly.TryParse(text, culture, DateTimeStyles.None, out var time)) return time;
        if (target == typeof(TimeSpan) && TimeSpan.TryParse(text, culture, out var span)) return span;
        if (target == typeof(DateTime) && DateTime.TryParse(text, culture, DateTimeStyles.RoundtripKind, out var date)) return date;
        if (target == typeof(DateTimeOffset) && DateTimeOffset.TryParse(text, culture, DateTimeStyles.AssumeUniversal, out var offset)) return offset;
        throw new FormatException();
    }

    private static object ParseNumber<T>(string text, CultureInfo culture) where T : INumberBase<T>
    {
        var style = IsIntegerType(typeof(T)) ? NumberStyles.Integer : NumberStyles.Float;
        if (T.TryParse(text, style, culture, out var value) && T.IsFinite(value))
            return value;
        throw new FormatException();
    }

    public static Type Unwrap(Type type)
    {
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Optional<>))
            type = type.GetGenericArguments()[0];
        return Nullable.GetUnderlyingType(type) ?? type;
    }

    private static bool IsIntegerType(Type type) => type != typeof(double) && type != typeof(float) &&
        type != typeof(Half) && type != typeof(decimal);

    public static bool Unsupported(Type type) => type.IsPointer || type.IsByRef || type.IsByRefLike ||
        typeof(Delegate).IsAssignableFrom(type) || typeof(Stream).IsAssignableFrom(type) ||
        typeof(Task).IsAssignableFrom(type) || typeof(Thread).IsAssignableFrom(type) ||
        typeof(System.Runtime.InteropServices.SafeHandle).IsAssignableFrom(type) ||
        typeof(Type).IsAssignableFrom(type) || typeof(MemberInfo).IsAssignableFrom(type) ||
        typeof(CancellationTokenSource).IsAssignableFrom(type) || type == typeof(CancellationToken) ||
        type == typeof(ValueTask) || type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ValueTask<>);
}
