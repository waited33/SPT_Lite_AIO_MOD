using Mono.Cecil;
using Mono.Cecil.Cil;
var path = Environment.GetEnvironmentVariable("ILDUMP_DLL") ?? @"E:\SPT-AK\Client.1.3.5.1.48982\SPT_Runtime\SPTarkov.Server.Core.dll";
var asm = AssemblyDefinition.ReadAssembly(path, new ReaderParameters { ReadSymbols = false });
string typeFilter = args[0];
string methodFilter = args.Length > 1 ? args[1] : "";
if (args[0] == "--types")
{
    foreach (var t in asm.MainModule.Types.SelectMany(AllTypes))
        if (t.FullName.Contains( args.Length > 1 ? args[1] : "" )) Console.WriteLine(t.FullName);
    return;
}
if (args[0] == "--members")
{
    foreach (var t in asm.MainModule.Types.SelectMany(AllTypes))
    {
        if (!t.FullName.Contains(args.Length > 1 ? args[1] : "")) continue;
        Console.WriteLine("== " + t.FullName);
        foreach (var f in t.Fields) Console.WriteLine($"  field {f.FieldType.Name} {f.Name}");
        foreach (var p in t.Properties) Console.WriteLine($"  prop {p.PropertyType.Name} {p.Name}");
        foreach (var m in t.Methods) Console.WriteLine($"  method {m.ReturnType.Name} {m.Name}({string.Join(", ", m.Parameters.Select(x => x.ParameterType.Name + " " + x.Name))})");
    }
    return;
}
if (args[0] == "--attrs")
{
    foreach (var t in asm.MainModule.Types.SelectMany(AllTypes))
    {
        if (!t.FullName.Contains(args.Length > 1 ? args[1] : "")) continue;
        Console.WriteLine("== " + t.FullName);
        foreach (var p in t.Properties)
        {
            var attrs = p.CustomAttributes.Concat(p.GetMethod?.CustomAttributes ?? Enumerable.Empty<CustomAttribute>())
                .Select(a => a.AttributeType.Name + "(" + string.Join(", ", a.ConstructorArguments.Select(c => c.Value)) + ")");
            Console.WriteLine($"  prop {p.PropertyType.Name} {p.Name} : {string.Join(" ", attrs)}");
        }
        foreach (var f in t.Fields)
        {
            var attrs = f.CustomAttributes.Select(a => a.AttributeType.Name + "(" + string.Join(", ", a.ConstructorArguments.Select(c => c.Value)) + ")");
            Console.WriteLine($"  field {f.FieldType.Name} {f.Name} : {string.Join(" ", attrs)}");
        }
    }
    return;
}
if (args[0] == "--callers")
{
    string target = args[1];
    foreach (var t in asm.MainModule.Types.SelectMany(AllTypes))
    {
        foreach (var m in t.Methods)
        {
            if (!m.HasBody) continue;
            foreach (var i in m.Body.Instructions)
            {
                string refName = i.Operand switch
                {
                    MethodReference mr => mr.DeclaringType.Name + "::" + mr.Name,
                    FieldReference fr => fr.DeclaringType.Name + "::" + fr.Name,
                    _ => ""
                };
                if (refName != "" && refName.Contains(target))
                {
                    Console.WriteLine($"{t.FullName}::{m.Name} -> {refName}");
                    break;
                }
            }
        }
    }
    return;
}
foreach (var t in asm.MainModule.Types.SelectMany(AllTypes))
{
    if (!t.FullName.Contains(typeFilter)) continue;
    foreach (var m in t.Methods)
    {
        if (methodFilter != "" && !m.Name.Contains(methodFilter)) continue;
        Console.WriteLine($"\n==== {t.FullName}::{m.Name}({string.Join(", ", m.Parameters.Select(p => p.ParameterType.Name + " " + p.Name))})");
        if (!m.HasBody) continue;
        foreach (var v in m.Body.Variables) Console.WriteLine($"  local {v.VariableType.FullName} V_{v.Index}");
        foreach (var i in m.Body.Instructions)
        {
            string operand = i.Operand switch
            {
                string s => "\"" + s + "\"",
                Instruction ins => $"IL_{ins.Offset:x4}",
                Instruction[] arr => string.Join(",", arr.Select(x => $"IL_{x.Offset:x4}")),
                MethodReference mr => mr.DeclaringType.Name + "::" + mr.Name,
                FieldReference fr => fr.DeclaringType.Name + "::" + fr.Name,
                double d => "R:" + d.ToString("R"),
                _ => i.Operand?.ToString()
            };
            Console.WriteLine($"  IL_{i.Offset:x4}: {i.OpCode} {operand}");
        }
    }
}
static IEnumerable<TypeDefinition> AllTypes(TypeDefinition t)
{
    yield return t;
    if (!t.HasNestedTypes) yield break;
    foreach (var n in t.NestedTypes) foreach (var x in AllTypes(n)) yield return x;
}
