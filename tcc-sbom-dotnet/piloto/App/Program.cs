using PilotoTcc;

#if CHAMADA_ENCADEADA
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
#if !CHAMADA_POR_DELEGATE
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
