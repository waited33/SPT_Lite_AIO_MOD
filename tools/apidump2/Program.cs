using System.Reflection;
using System.Runtime.Loader;

var runtime = @"E:\SPT-AK\Client.1.3.5.1.48982\SPT_Runtime";
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
	var candidate = Path.Combine(runtime, name.Name + ".dll");
	return File.Exists(candidate) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(candidate) : null;
};
var core = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(runtime, "SPTarkov.Server.Core.dll"));
var common = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(runtime, "SPTarkov.Common.dll"));
var di = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(runtime, "SPTarkov.DI.dll"));
var types = new List<Type>();
foreach (var asm in new[]{core, common, di}) {
  try { types.AddRange(asm.GetTypes()); } catch (ReflectionTypeLoadException ex) { types.AddRange(ex.Types.Where(t => t != null)); }
}
foreach (var filter in args) {
  var matched = types.Where(t => t.Name == filter || t.FullName == filter || t.FullName.EndsWith("." + filter)).OrderBy(t => t.FullName).ToList();
  if (matched.Count == 0) Console.WriteLine("// NO MATCH " + filter);
  foreach (var t in matched) {
    Console.WriteLine($"==== {t.FullName} : {t.BaseType?.Name}");
    if (t.IsEnum) { foreach (var n in Enum.GetNames(t)) Console.WriteLine($"  {n} = {Convert.ToInt64(Enum.Parse(t, n))}"); continue; }
    var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    foreach (var p in t.GetProperties(flags)) { try { Console.WriteLine($"  prop {Short(p.PropertyType)} {p.Name}"); } catch { Console.WriteLine($"  prop {p.Name} <err>"); } }
    foreach (var f in t.GetFields(flags)) { try { Console.WriteLine($"  field {Short(f.FieldType)} {f.Name}"); } catch { Console.WriteLine($"  field {f.Name} <err>"); } }
    foreach (var m in t.GetMethods(flags).Where(m => !m.IsSpecialName || m.Name.StartsWith("op_"))) { try { Console.WriteLine($"  method {Short(m.ReturnType)} {m.Name}({string.Join(", ", m.GetParameters().Select(p => Short(p.ParameterType) + " " + p.Name))})"); } catch { Console.WriteLine($"  method {m.Name} <err>"); } }
  }
}
string Short(Type t) { if (t.IsGenericType) return t.Name.Split('`')[0] + "<" + string.Join(",", t.GetGenericArguments().Select(Short)) + ">"; return t.Name; }
