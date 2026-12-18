using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;

const string inventario = "project.assets.json";
var root = Directory.GetCurrentDirectory();
bool politicaOriginal = args.Contains("--politica-original", StringComparer.Ordinal);
string pastaResultados = politicaOriginal ? "resultados-politica-original" : "resultados";
try
{
    var json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, WriteIndented = true };
    var alerta = JsonSerializer.Deserialize<Alerta>(File.ReadAllText("alerta-simulado.json"), json)
        ?? throw new InvalidOperationException("Alerta simulado ausente.");
    Directory.CreateDirectory(pastaResultados);
    var csv = new List<string> { "cenario;alerta;pacote;versao;analise_por_pacote;analise_por_alcancabilidade;esperado;conferiu;tempo_sbom_ms;tempo_analise_ms;evidencia" };
    bool ok = true;
    foreach (var (cenario, esperado) in new[]
    {
        ("ComChamada", "Alcançável"),
        ("SemChamada", "Não alcançado"),
        ("ChamadaEncadeada", "Alcançável"),
        ("MetodoNaoInvocado", "Não alcançado"),
        ("ChamadaPorDelegate", "Inconclusivo"),
        ("CallvirtInstancia", politicaOriginal ? "Inconclusivo" : "Alcançável"),
        ("CallvirtInterface", "Inconclusivo")
    })
    {
        string output = Path.GetFullPath(Path.Combine(pastaResultados, cenario));
        Directory.CreateDirectory(output);
        await Dotnet("build", "App/App.csproj", "-c", cenario, "--nologo");

        var clock = Stopwatch.StartNew();
        using var assets = JsonDocument.Parse(File.ReadAllText(Path.Combine("App", "obj", inventario)));
        var packages = assets.RootElement.GetProperty("libraries").EnumerateObject()
            .Where(p => p.Value.GetProperty("type").GetString() == "package")
            .Select(p => p.Name.Split('/', 2))
            .Select(p => new { type = "library", name = p[0], version = p[1], purl = $"pkg:nuget/{p[0]}@{p[1]}" })
            .OrderBy(p => p.name, StringComparer.OrdinalIgnoreCase).ToArray();
        File.WriteAllText(Path.Combine(output, "sbom.cdx.json"),
            JsonSerializer.Serialize(new { bomFormat = "CycloneDX", specVersion = "1.5", version = 1, components = packages }, json));
        var sbomMs = clock.Elapsed.TotalMilliseconds;
        bool baseline = packages.Any(p => p.name.Equals(alerta.Package, StringComparison.OrdinalIgnoreCase)
            && p.version == alerta.Version);

        clock.Restart();
        var bin = Path.GetFullPath(Path.Combine("App", "bin", cenario, "net8.0"));
        var (status, evidence) = baseline
            ? Alcance.Analisar(bin, alerta, politicaOriginal)
            : ("Inconclusivo", "Pacote de controle ausente do inventário.");
        var analysisMs = clock.Elapsed.TotalMilliseconds;
        bool conferiuOpcode = cenario switch
        {
            "CallvirtInstancia" => evidence.Contains(
                politicaOriginal ? "callvirt não resolvida: ChamadorInstancia.Executar" : "[callvirt] ChamadorInstancia.Executar",
                StringComparison.Ordinal),
            "CallvirtInterface" => evidence.Contains("callvirt não resolvida: IChamador.Executar", StringComparison.Ordinal),
            _ => true
        };
        bool conferiu = baseline && status == esperado && conferiuOpcode;
        ok &= conferiu;
        csv.Add(string.Join(';', cenario, alerta.Id, alerta.Package, alerta.Version,
            baseline ? "Sinalizado" : "Não sinalizado", status, esperado,
            conferiu ? "Sim" : "Não", Ms(sbomMs), Ms(analysisMs), Campo(evidence)));
        Console.WriteLine($"{cenario}: {(baseline ? "Sinalizado" : "Não sinalizado")} / {status} | {evidence}");
    }
    File.WriteAllLines(Path.Combine(root, pastaResultados, "comparacao.csv"), csv, new UTF8Encoding(true));
    return ok ? 0 : 1;
}
catch (Exception e)
{
    Console.Error.WriteLine(e.Message);
    Console.Error.WriteLine("Execute a partir da raiz do ZIP, depois de gerar o pacote local conforme o README.");
    return 1;
}

static string Ms(double value) => value.ToString("F3", CultureInfo.InvariantCulture);
static string Campo(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";

static async Task Dotnet(params string[] args)
{
    var info = new ProcessStartInfo("dotnet") { UseShellExecute = false };
    foreach (var arg in args) info.ArgumentList.Add(arg);
    using var process = Process.Start(info) ?? throw new InvalidOperationException("SDK .NET não encontrado.");
    await process.WaitForExitAsync();
    if (process.ExitCode != 0) throw new InvalidOperationException($"dotnet {string.Join(' ', args)} falhou.");
}

record Alerta(string Id, string Package, string Version, string Assembly, string Method);

static class Alcance
{
    private static readonly Dictionary<short, OpCode> Opcodes = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.FieldType == typeof(OpCode))
        .Select(f => (OpCode)f.GetValue(null)!).DistinctBy(op => op.Value).ToDictionary(op => op.Value);

    public static (string status, string evidencia) Analisar(string bin, Alerta alerta, bool politicaOriginal)
    {
        // Apenas os binários controlados do app e da biblioteca, sem executar seus pontos de entrada.
        var ctx = new AssemblyLoadContext("Fixture-" + Guid.NewGuid(), isCollectible: true);
        try
        {
            var biblioteca = ctx.LoadFromAssemblyPath(Path.Combine(bin, alerta.Assembly + ".dll"));
            var app = ctx.LoadFromAssemblyPath(Path.Combine(bin, "App.dll"));
            var entry = app.EntryPoint ?? throw new InvalidOperationException("Ponto de entrada ausente.");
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
                        && !politicaOriginal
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
                    if (owner == biblioteca && Nome(called) == alerta.Method) return ("Alcançável", path);
                    queue.Enqueue((called, path));
                }
            }
            return motivoParcial is not null
                ? ("Inconclusivo", motivoParcial)
                : ("Não alcançado", "Nenhum caminho de chamadas diretas nos dois binários controlados.");
        }
        catch (Exception e)
        {
            return ("Inconclusivo", e.Message);
        }
        finally { ctx.Unload(); }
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
