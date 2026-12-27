using System.Runtime.Loader;

var game = @"E:\SPT-AK\Client.1.3.5.1.489821";
var core = Path.Combine(game, "BepInEx", "core");
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    var p = Path.Combine(core, name.Name + ".dll");
    return File.Exists(p) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(p) : null;
};

Probe.Run(game, args.Length > 0 ? args[0] : "EFT.BaseSkill", args.Length > 1 ? args[1] : "");

static class Probe
{
    public static void Run(string game, string typeFilter, string methodFilter)
    {
        var unityVersion = Cpp2IL.Core.Cpp2IlApi.DetermineUnityVersion(Path.Combine(game, "UnityPlayer.dll"), Path.Combine(game, "EscapeFromTarkov_Data"));
        Console.WriteLine("Unity " + unityVersion);
        LibCpp2IL.LibCpp2IlBinaryRegistry.RegisterBuiltInBinarySupport();
        Cpp2IL.Core.Api.InstructionSetRegistry.RegisterInstructionSet<Cpp2IL.Core.InstructionSets.X86InstructionSet>(LibCpp2IL.DefaultInstructionSets.X86_64);
        Cpp2IL.Core.Cpp2IlApi.InitializeLibCpp2Il(
            Path.Combine(game, "GameAssembly.dll"),
            Path.Combine(game, @"EscapeFromTarkov_Data\il2cpp_data\Metadata\global-metadata.dat"),
            unityVersion,
            false);

        var app = Cpp2IL.Core.Cpp2IlApi.CurrentAppContext;
        if (typeFilter == "--fields")
        {
            foreach (var t in app.AllTypes)
            {
                if (!t.FullName.Contains(methodFilter)) continue;
                Console.WriteLine($"\n== {t.FullName} : {t.BaseType?.FullName}");
                foreach (var f in t.Fields)
                    Console.WriteLine($"  field {f.Name} : {f.FieldType} @0x{f.Offset:X} [{f.Attributes}]");
            }
            return;
        }
        if (typeFilter == "--refs")
        {
            // Scan every method's IL for references containing methodFilter.
            var needle = methodFilter;
            foreach (var t in app.AllTypes)
            {
                foreach (var m in t.Methods)
                {
                    try
                    {
                        m.Analyze();
                        if (m.ControlFlowGraph == null) continue;
                        foreach (var i in m.ControlFlowGraph.Instructions)
                        {
                            var s = i.ToString();
                            if (s.Contains(needle))
                            {
                                Console.WriteLine($"{t.FullName}::{m.Name} -> {s.Trim()}");
                                break;
                            }
                        }
                    }
                    catch { }
                }
            }
            return;
        }
        foreach (var t in app.AllTypes)
        {
            if (typeFilter.StartsWith("=") ? t.FullName != typeFilter.Substring(1) : !t.FullName.Contains(typeFilter)) continue;
            foreach (var m in t.Methods)
            {
                if (methodFilter != "" && !m.Name.Contains(methodFilter)) continue;
                Console.WriteLine($"\n==== {t.FullName}::{m.Name}");
                try
                {
                    m.Analyze();
                    if (m.ControlFlowGraph != null)
                    {
                        foreach (var i in m.ControlFlowGraph.Instructions)
                            Console.WriteLine("  " + i);
                    }
                    var asmText = Cpp2IL.Core.Api.InstructionSetRegistry.GetInstructionSet(LibCpp2IL.DefaultInstructionSets.X86_64).PrintAssembly(m);
                    Console.WriteLine("  --- native ---");
                    foreach (var line in (asmText ?? "").Split('\n'))
                        Console.WriteLine("  " + line.TrimEnd());
                }
                catch (Exception e)
                {
                    Console.WriteLine("  ERROR: " + e.Message);
                }
            }
        }
    }
}
