using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

namespace Sunmeat.Morph;

internal sealed class Contract
{
    private static readonly ConditionalWeakTable<Type, Contract> Cache = new();
    public static Contract For(Type type) => Cache.GetValue(type, static value => new Contract(value));

    private Contract(Type type)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        var members = new List<Member>();
        var annotations = new NullabilityInfoContext();
        for (Type? current = type; current is not null; current = current.BaseType)
        {
            foreach (var item in current.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (item is not FieldInfo && item is not PropertyInfo { } ||
                    item is PropertyInfo indexer && indexer.GetIndexParameters().Length != 0)
                    continue;
                if (names.Add(item.Name))
                    members.Add(new Member(item, annotations));
            }
        }
        Members = [.. members.OrderBy(item => item.Name, StringComparer.Ordinal)];
        Constructors = [.. type.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .Select(ctor => new Constructor(ctor, annotations))];
    }

    public Member[] Members { get; }
    public Constructor[] Constructors { get; }

    internal sealed class Member
    {
        private readonly Lazy<Func<object, object?>> reader;
        private readonly Lazy<Action<object, object?>> writer;
        public Member(MemberInfo info, NullabilityInfoContext context)
        {
            Info = info;
            Ignored = Attribute.IsDefined(info, typeof(MorphIgnoreAttribute), inherit: true);
            Required = Attribute.IsDefined(info, typeof(RequiredMemberAttribute), inherit: true);
            if (info is FieldInfo field)
            {
                Type = field.FieldType;
                CanRead = true;
                CanWrite = !field.IsInitOnly;
                AcceptsNull = Nullability.Accepts(Type, context.Create(field).WriteState);
            }
            else
            {
                var property = (PropertyInfo)info;
                Type = property.PropertyType;
                CanRead = property.GetMethod?.IsPublic == true;
                CanWrite = property.SetMethod?.IsPublic == true;
                InitOnly = property.SetMethod?.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)) == true;
                AcceptsNull = Nullability.Accepts(Type, context.Create(property).WriteState);
            }

            if (Type.IsByRefLike || Type.IsPointer || Type.IsByRef)
                CanRead = CanWrite = false;
            reader = new Lazy<Func<object, object?>>(CompileRead);
            writer = new Lazy<Action<object, object?>>(CompileWrite);
        }
        public string Name => Info.Name;
        public Type Type { get; }
        public MemberInfo Info { get; }
        public bool Ignored { get; }
        public bool Required { get; }
        public bool CanRead { get; }
        public bool CanWrite { get; }
        public bool InitOnly { get; }
        public bool AcceptsNull { get; }

        public object? Read(object instance, bool compiled)
        {
            if (compiled)
                return reader.Value(instance);
            try { return Info is FieldInfo field ? field.GetValue(instance) : ((PropertyInfo)Info).GetValue(instance); }
            catch (TargetInvocationException error) when (error.InnerException is not null)
            {
                ExceptionDispatchInfo.Throw(error.InnerException);
                throw;
            }
        }

        public void Write(object instance, object? value, bool compiled)
        {
            if (compiled && !instance.GetType().IsValueType && !InitOnly)
            {
                writer.Value(instance, value);
                return;
            }
            try
            {
                if (Info is FieldInfo field)
                    field.SetValue(instance, value);
                else
                    ((PropertyInfo)Info).SetValue(instance, value);
            }
            catch (TargetInvocationException error) when (error.InnerException is not null)
            {
                ExceptionDispatchInfo.Throw(error.InnerException);
            }
        }

        private Func<object, object?> CompileRead()
        {
            var input = Expression.Parameter(typeof(object));
            var access = Expression.MakeMemberAccess(Expression.Convert(input, Info.DeclaringType!), Info);
            return Expression.Lambda<Func<object, object?>>(Expression.Convert(access, typeof(object)), input).Compile();
        }

        private Action<object, object?> CompileWrite()
        {
            var input = Expression.Parameter(typeof(object));
            var value = Expression.Parameter(typeof(object));
            var access = Expression.MakeMemberAccess(Expression.Convert(input, Info.DeclaringType!), Info);
            return Expression.Lambda<Action<object, object?>>(
                Expression.Assign(access, Expression.Convert(value, Type)), input, value).Compile();
        }
    }

    internal sealed class Constructor
    {
        private readonly Lazy<Func<object?[], object>> factory;
        public Constructor(ConstructorInfo info, NullabilityInfoContext context)
        {
            Info = info;
            Parameters = [.. info.GetParameters().Select(parameter =>
                new Argument(parameter, Nullability.Accepts(parameter.ParameterType, context.Create(parameter).ReadState)))];
            SetsRequired = info.IsDefined(typeof(System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute));
            factory = new Lazy<Func<object?[], object>>(Compile);
        }
        public ConstructorInfo Info { get; }
        public Argument[] Parameters { get; }
        public bool SetsRequired { get; }
        public object Create(object?[] values, bool compiled)
        {
            if (compiled)
                return factory.Value(values);
            try { return Info.Invoke(values); }
            catch (TargetInvocationException error) when (error.InnerException is not null)
            {
                ExceptionDispatchInfo.Throw(error.InnerException);
                throw;
            }
        }

        private Func<object?[], object> Compile()
        {
            var supplied = Expression.Parameter(typeof(object[]));
            var values = Parameters.Select((parameter, index) =>
                Expression.Convert(Expression.ArrayIndex(supplied, Expression.Constant(index)), parameter.Type));
            return Expression.Lambda<Func<object?[], object>>(Expression.Convert(Expression.New(Info, values), typeof(object)), supplied).Compile();
        }
    }

    internal sealed record Argument(ParameterInfo Info, bool AcceptsNull)
    {
        public string Name => Info.Name ?? "";
        public Type Type => Info.ParameterType;
    }
}

internal static class Nullability
{
    public static bool Accepts(Type type, NullabilityState state = NullabilityState.Unknown) =>
        Nullable.GetUnderlyingType(type) is not null || !type.IsValueType && state != NullabilityState.NotNull;
}
