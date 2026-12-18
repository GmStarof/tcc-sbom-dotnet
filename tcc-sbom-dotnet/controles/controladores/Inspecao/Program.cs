using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using ApiControle;
using BibliotecaControle;
using Microsoft.AspNetCore.Mvc;

// Somente a API e o formatador benignos deste controle. Sem argumentos para alvos externos.
var app = typeof(ComChamadaController).Assembly;
var lib = typeof(Texto).Assembly;
var target = typeof(Texto).GetMethod(nameof(Texto.Padronizar), [typeof(string)])
    ?? throw new InvalidOperationException("Controle benigno ausente.");
var actions = app.GetTypes()
    .Where(t => !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t) && Has(t, typeof(ApiControllerAttribute)))
    .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
    .Where(m => Has(m, typeof(HttpGetAttribute)) && !Has(m, typeof(NonActionAttribute)))
    .OrderBy(m => Nome(m), StringComparer.Ordinal).ToArray();
var esperados = new Dictionary<string, string>(StringComparer.Ordinal)
{
    ["ApiControle.ComChamadaController.Ler"] = "Alcançável",
    ["ApiControle.SemChamadaController.Ler"] = "Não alcançado no escopo"
};
if (!actions.Select(Nome).SequenceEqual(esperados.Keys))
    throw new InvalidOperationException("Os pontos de entrada encontrados não são exatamente as duas ações esperadas.");
var rows = new List<string> { "ponto_de_entrada;esperado;observado;conferiu;evidencia" };
foreach (var m in actions)
{
    var (status, evidence) = Alcance.Analisar(m, app, lib, target);
    var name = Nome(m);
    bool ok = status == esperados[name] &&
        (name != "ApiControle.ComChamadaController.Ler" ||
         evidence.Contains("[callvirt] ApiControle.Normalizador.Formatar", StringComparison.Ordinal));
    rows.Add(string.Join(';', name, esperados[name], status, ok ? "Sim" : "Não", Esc(evidence)));
    Console.WriteLine($"{name}: {status} | {evidence}");
}
Directory.CreateDirectory("Resultados");
File.WriteAllLines(Path.Combine("Resultados","controllers.csv"), rows, new UTF8Encoding(true));
return rows.Skip(1).All(x => x.Split(';')[3] == "Sim") ? 0 : 1;

static bool Has(MemberInfo m, Type attr) => m.GetCustomAttributesData().Any(a => a.AttributeType == attr);
static string Nome(MethodBase m) => $"{m.DeclaringType?.FullName}.{m.Name}";
static string Esc(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";

static class Alcance
{
    private static readonly Dictionary<short, OpCode> Opcodes = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.FieldType == typeof(OpCode))
        .Select(f => (OpCode)f.GetValue(null)!).DistinctBy(op => op.Value).ToDictionary(op => op.Value);

    public static (string status, string evidencia) Analisar(MethodInfo entry, Assembly app, Assembly biblioteca,
        MethodInfo alvo)
    {
        try
        {
            var queue = new Queue<(MethodBase method, string path)>();
            queue.Enqueue((entry, Nome(entry)));
            var seen = new HashSet<MethodBase>();
            string? motivoParcial = null;
            while (queue.TryDequeue(out var item))
            {
                if (!seen.Add(item.method)) continue;
                foreach (var (op, called) in Chamadas(item.method))
                {
                    // Restrito aos controles benignos deste pacote.
                    // callvirt pode chamar um método de instância concreto não virtual.
                    bool callvirtSemDespacho = op == OpCodes.Callvirt
                                                && called is MethodInfo { IsVirtual: false, IsStatic: false, IsAbstract: false, DeclaringType: { IsInterface: false } };
                    if (called is null || (op == OpCodes.Callvirt && !callvirtSemDespacho) ||
                        op == OpCodes.Calli || op == OpCodes.Ldftn || op == OpCodes.Ldvirtftn)
                    {
                        motivoParcial ??= $"{op.Name} não resolvida: {(called is null ? "destino indisponível" : Nome(called))}";
                        continue;
                    }
                    var owner = called.DeclaringType?.Assembly;
                    if (owner != app && owner != biblioteca) continue;
                    string path = item.path + $" -> [{op.Name}] " + Nome(called);
                    if (owner == biblioteca && called.Equals(alvo)) return ("Alcançável", path);
                    queue.Enqueue((called, path));
                }
            }
            return motivoParcial is not null
                ? ("Inconclusivo", motivoParcial)
                : ("Não alcançado no escopo", "Nenhum caminho de chamadas diretas a partir desta ação, nos dois assemblies de controle.");
        }
        catch (Exception e)
        {
            return ("Inconclusivo", e.Message);
        }
    }

    private static string Nome(MethodBase m) => $"{m.DeclaringType?.FullName}.{m.Name}";

    private static IEnumerable<(OpCode op, MethodBase? method)> Chamadas(MethodBase method)
    {
        byte[] il = method.GetMethodBody()?.GetILAsByteArray()
            ?? throw new InvalidOperationException("Corpo de método indisponível: " + Nome(method));
        int p = 0;
        while (p < il.Length)
        {
            byte b = il[p++];
            var op = Opcodes[b == 0xfe ? unchecked((short)(0xfe00 | il[p++])) : (short)b];
            if (op == OpCodes.Calli)
            {
                yield return (op, null);
            }
            else if (op == OpCodes.Call || op == OpCodes.Callvirt || op == OpCodes.Newobj ||
                     op == OpCodes.Ldftn || op == OpCodes.Ldvirtftn)
            {
                MethodBase? target;
                try { target = method.Module.ResolveMethod(BitConverter.ToInt32(il, p)); }
                catch (ArgumentException) { target = null; }
                yield return (op, target);
            }
            p += op.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => checked(4 + 4 * BitConverter.ToInt32(il, p)),
                OperandType.InlineBrTarget or OperandType.InlineField or OperandType.InlineI or
                OperandType.InlineMethod or OperandType.InlineSig or OperandType.InlineString or
                OperandType.InlineTok or OperandType.InlineType or OperandType.ShortInlineR => 4,
                _ => throw new InvalidOperationException("Operando IL não tratado: " + op.OperandType)
            };
        }
    }
}
