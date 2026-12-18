using PilotoTcc;

#if CALLVIRT_INSTANCIA
Console.WriteLine(Controles.Instancia(new ChamadorInstancia(), "  exemplo  "));
#elif CALLVIRT_INTERFACE
IChamador chamador = args.Length == 0 ? new ChamadorCompleto() : new ChamadorResumo();
Console.WriteLine(Controles.Interface(chamador, "  exemplo  "));
#elif CHAMADA_ENCADEADA
Console.WriteLine(Encadear("  exemplo  "));
#elif METODO_NAO_INVOCADO
Console.WriteLine(ProcessarResumo("  exemplo  "));
#elif CHAMADA_POR_DELEGATE
Func<string, string> formatar = Texto.Padronizar;
Console.WriteLine(formatar("  exemplo  "));
#else
Console.WriteLine(Executar("  exemplo  "));
#endif

#if CHAMADA_ENCADEADA
static string Encadear(string valor) => PassoIntermediario(valor);
static string PassoIntermediario(string valor) => Texto.Padronizar(valor);
#elif METODO_NAO_INVOCADO
static string ProcessarResumo(string valor) => Modos.Resumo(valor);
#else
#if !CHAMADA_POR_DELEGATE && !CALLVIRT_INSTANCIA && !CALLVIRT_INTERFACE
static string Executar(string valor)
{
#if COM_CHAMADA
    return Texto.Padronizar(valor);
#else
    return Texto.Resumir(valor);
#endif
}
#endif
#endif

#if METODO_NAO_INVOCADO
static class Modos
{
    public static string Resumo(string valor) => Texto.Resumir(valor);
    public static string Completo(string valor) => Texto.Padronizar(valor);
}
#endif

#if CALLVIRT_INSTANCIA
static class Controles
{
    public static string Instancia(ChamadorInstancia chamador, string texto) => chamador.Executar(texto);
}
sealed class ChamadorInstancia
{
    public string Executar(string texto) => Texto.Padronizar(texto);
}
#endif

#if CALLVIRT_INTERFACE
static class Controles
{
    public static string Interface(IChamador chamador, string texto) => chamador.Executar(texto);
}
interface IChamador
{
    string Executar(string texto);
}
sealed class ChamadorCompleto : IChamador
{
    public string Executar(string texto) => Texto.Padronizar(texto);
}
sealed class ChamadorResumo : IChamador
{
    public string Executar(string texto) => Texto.Resumir(texto);
}
#endif
