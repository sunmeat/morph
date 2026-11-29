using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;
using BenchmarkDotNet.Attributes;
using Sunmeat.Morph;

[MemoryDiagnoser]
public class MemberCountMappingBenchmarks
{
    [Params(10, 50, 100)] public int Members { get; set; }
    private object source = null!;
    private Func<object, object> direct = null!;
    private Func<object, object> morph = null!;

    [GlobalSetup]
    public void Prepare()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("MorphBenchmarkShapes"), AssemblyBuilderAccess.RunAndCollect);
        var module = assembly.DefineDynamicModule("Shapes");
        var input = DefineShape(module, "Input", Members);
        var output = DefineShape(module, "Output", Members);
        source = Activator.CreateInstance(input)!;
        var inputFields = input.GetFields();
        for (var i = 0; i < inputFields.Length; i++)
            inputFields[i].SetValue(source, i + 1);

        var argument = Expression.Parameter(typeof(object), "source");
        var typed = Expression.Convert(argument, input);
        var outputFields = output.GetFields();
        var assignments = outputFields.Select(field => Expression.Bind(field, Expression.Field(typed, field.Name)));
        direct = Expression.Lambda<Func<object, object>>(Expression.MemberInit(Expression.New(output), assignments), argument).Compile();
        morph = typeof(MemberCountMappingBenchmarks).GetMethod(nameof(Map), BindingFlags.Static | BindingFlags.NonPublic)!
            .MakeGenericMethod(output).CreateDelegate<Func<object, object>>();
        var expected = DirectAssignments();
        var actual = MorphMap();
        if (outputFields.Any(field => !Equals(field.GetValue(expected), field.GetValue(actual))))
            throw new InvalidOperationException("Wide mappings must assign equivalent values.");
    }

    [Benchmark(Baseline = true)] public object DirectAssignments() => direct(source);
    [Benchmark] public object MorphMap() => morph(source);

    private static object Map<T>(object source) => Morph.Map<T>(source)!;

    private static Type DefineShape(ModuleBuilder module, string name, int count)
    {
        var builder = module.DefineType(name, TypeAttributes.Public | TypeAttributes.Sealed);
        builder.DefineDefaultConstructor(MethodAttributes.Public);
        for (var i = 0; i < count; i++)
            builder.DefineField("Value" + i, typeof(int), FieldAttributes.Public);
        return builder.CreateType()!;
    }
}

[MemoryDiagnoser]
public class DepthMappingBenchmarks
{
    private Branch source = null!;

    [GlobalSetup]
    public void Prepare()
    {
        source = new Branch { Id = 31 };
        for (var id = 30; id >= 0; id--)
            source = new Branch { Id = id, Next = source };
        var actual = MorphTree();
        var expected = ManualTree();
        while (expected is not null)
        {
            if (actual is null || actual.Id != expected.Id)
                throw new InvalidOperationException("Nested mappings must produce equivalent chains.");
            expected = expected.Next;
            actual = actual.Next;
        }
        if (actual is not null)
            throw new InvalidOperationException("The mapped chain contains extra nodes.");
    }

    [Benchmark(Baseline = true)] public BranchView? ManualTree() => Copy(source);
    [Benchmark] public BranchView? MorphTree() => Morph.Map<BranchView>(source);

    private static BranchView? Copy(Branch? node) => node is null ? null : new BranchView { Id = node.Id, Next = Copy(node.Next) };

    public sealed class Branch { public int Id { get; set; } public Branch? Next { get; set; } }
    public sealed class BranchView { public int Id { get; set; } public BranchView? Next { get; set; } }
}
