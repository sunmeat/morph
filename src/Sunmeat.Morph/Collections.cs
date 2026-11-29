using System.Collections;
using System.Collections.Immutable;
using System.Reflection;
using System.Text.Json;

namespace Sunmeat.Morph;

internal static class Collections
{
    private static readonly MethodInfo CompleteListMethod = typeof(Collections).GetMethod(nameof(CompleteList), BindingFlags.Static | BindingFlags.NonPublic)!;
    private static readonly MethodInfo CompleteMapMethod = typeof(Collections).GetMethod(nameof(CompleteMap), BindingFlags.Static | BindingFlags.NonPublic)!;

    public static (Type Key, Type Value)? DictionaryTypes(Type type)
    {
        var contracts = type.GetInterfaces().Append(type).Where(item => item.IsGenericType &&
            (item.GetGenericTypeDefinition() == typeof(IDictionary<,>) ||
             item.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>) ||
             item.GetGenericTypeDefinition() == typeof(IImmutableDictionary<,>)))
            .Select(item => (Key: item.GenericTypeArguments[0], Value: item.GenericTypeArguments[1])).Distinct().ToArray();
        return contracts.Length == 1 ? contracts[0] : null;
    }

    public static Type? ItemType(Type type)
    {
        if (type == typeof(string))
            return null;
        if (type.IsArray)
            return type.IsSZArray ? type.GetElementType() : null;
        var results = type.GetInterfaces().Append(type).Where(item => item.IsGenericType &&
            item.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            .Select(item => item.GenericTypeArguments[0]).Distinct().ToArray();
        return results.Length == 1 ? results[0] : null;
    }

    public static bool IsDictionarySource(object value) => value is IDictionary || DictionaryTypes(value.GetType()) is not null ||
        value is JsonElement { ValueKind: JsonValueKind.Object };

    public static IEnumerable<KeyValuePair<object, object?>> Entries(object value)
    {
        if (value is JsonElement { ValueKind: JsonValueKind.Object } json)
        {
            foreach (var property in json.EnumerateObject())
                yield return new(property.Name, property.Value);
        }
        else if (value is IDictionary dictionary)
        {
            foreach (DictionaryEntry item in dictionary)
                yield return new(item.Key, item.Value);
        }
        else
        {
            foreach (var entry in (IEnumerable)value)
            {
                if (entry is null)
                    throw new InvalidOperationException("Dictionary entry is null.");
                var members = Contract.For(entry.GetType()).Members;
                var key = members.First(item => item.Name == "Key").Read(entry, false)!;
                yield return new(key, members.First(item => item.Name == "Value").Read(entry, false));
            }
        }
    }

    public static IEnumerable<object?> Items(object value)
    {
        if (value is JsonElement { ValueKind: JsonValueKind.Array } json)
        {
            foreach (var item in json.EnumerateArray())
                yield return item;
        }
        else
        {
            var type = value.GetType();
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ImmutableArray<>) &&
                (bool)type.GetProperty("IsDefault")!.GetValue(value)!)
                yield break;
            foreach (var item in (IEnumerable)value)
                yield return item;
        }
    }

    public static object? ExtensionShell(Type target, Type item, object source)
    {
        if (target.IsArray)
            return null;
        var type = target.IsGenericType ? target.GetGenericTypeDefinition() : target;
        if (type == typeof(HashSet<>) && source.GetType() == target)
            return Activator.CreateInstance(target, target.GetProperty("Comparer")!.GetValue(source));
        if (type == typeof(List<>) || type == typeof(HashSet<>) || type == typeof(Queue<>) ||
            type == typeof(Stack<>) || type == typeof(LinkedList<>))
            return Activator.CreateInstance(target);
        if (target.IsInterface)
        {
            var concrete = (type == typeof(ISet<>) || type == typeof(IReadOnlySet<>) ? typeof(HashSet<>) : typeof(List<>))
                .MakeGenericType(item);
            if (target.IsAssignableFrom(concrete))
                return Activator.CreateInstance(concrete);
        }
        return null;
    }

    public static bool SupportsSequence(Type target, Type item)
    {
        if (target.IsArray)
            return target.IsSZArray;
        var type = target.IsGenericType ? target.GetGenericTypeDefinition() : target;
        if (type == typeof(List<>) || type == typeof(HashSet<>) || type == typeof(Queue<>) || type == typeof(Stack<>) ||
            type == typeof(LinkedList<>) || type == typeof(ImmutableArray<>) || type == typeof(ImmutableList<>) ||
            type == typeof(ImmutableHashSet<>) || type == typeof(IImmutableList<>) || type == typeof(IImmutableSet<>))
            return true;
        return target.IsInterface && (target.IsAssignableFrom(typeof(List<>).MakeGenericType(item)) ||
            target.IsAssignableFrom(typeof(HashSet<>).MakeGenericType(item)));
    }

    public static object FinishSequence(Type target, Type item, object? shell, object?[] mapped, object? source) =>
        CompleteListMethod.MakeGenericMethod(item)
            .CreateDelegate<Func<Type, object?, object?[], object?, object>>()(target, shell, mapped, source);

    private static object CompleteList<T>(Type target, object? shell, object?[] mapped, object? source)
    {
        IEnumerable<T> Cast() => mapped.Select(value => (T)value!);
        switch (shell)
        {
            case T[] array:
                for (var i = 0; i < array.Length; i++)
                    array[i] = (T)mapped[i]!;
                return array;
            case List<T> list:
                list.AddRange(Cast());
                return list;
            case HashSet<T> set:
                set.UnionWith(Cast());
                return set;
            case Queue<T> queue:
                foreach (var value in Cast()) queue.Enqueue(value);
                return queue;
            case Stack<T> stack:
                for (var i = mapped.Length - 1; i >= 0; i--) stack.Push((T)mapped[i]!);
                return stack;
            case LinkedList<T> linked:
                foreach (var value in Cast()) linked.AddLast(value);
                return linked;
        }
        var type = target.GetGenericTypeDefinition();
        if (type == typeof(ImmutableArray<>)) return ImmutableArray.CreateRange(Cast());
        if (type == typeof(ImmutableList<>) || type == typeof(IImmutableList<>)) return ImmutableList.CreateRange(Cast());
        if (type == typeof(ImmutableHashSet<>) || type == typeof(IImmutableSet<>))
            return ImmutableHashSet.CreateRange(source is ImmutableHashSet<T> setSource ? setSource.KeyComparer : null, Cast());
        throw new InvalidOperationException("Unsupported sequence contract.");
    }

    public static bool SupportsMap(Type target, Type key, Type value)
    {
        var plain = typeof(Dictionary<,>).MakeGenericType(key, value);
        var immutable = typeof(ImmutableDictionary<,>).MakeGenericType(key, value);
        return target == plain || target == immutable || target.IsInterface &&
            (target.IsAssignableFrom(plain) || target.IsAssignableFrom(immutable));
    }

    public static IDictionary? MapShell(Type target, Type key, Type value, object source)
    {
        var plain = typeof(Dictionary<,>).MakeGenericType(key, value);
        if (!target.IsAssignableFrom(plain))
            return null;
        if (source.GetType() == plain)
            return (IDictionary)Activator.CreateInstance(plain, plain.GetProperty("Comparer")!.GetValue(source))!;
        return (IDictionary)Activator.CreateInstance(plain)!;
    }

    public static object FinishMap(Type key, Type value, KeyValuePair<object, object?>[] entries, object source) =>
        CompleteMapMethod.MakeGenericMethod(key, value)
            .CreateDelegate<Func<KeyValuePair<object, object?>[], object, object>>()(entries, source);

    private static object CompleteMap<TKey, TValue>(KeyValuePair<object, object?>[] entries, object source) where TKey : notnull
    {
        var builder = ImmutableDictionary.CreateBuilder<TKey, TValue>(source is ImmutableDictionary<TKey, TValue> map ? map.KeyComparer : null);
        foreach (var pair in entries)
            builder.Add((TKey)pair.Key, (TValue)pair.Value!);
        return builder.ToImmutable();
    }
}
