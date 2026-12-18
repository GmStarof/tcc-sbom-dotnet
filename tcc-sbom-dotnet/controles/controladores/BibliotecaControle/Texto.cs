namespace BibliotecaControle;
public static class Texto
{
    public static string Padronizar(string texto) => texto.Trim().ToUpperInvariant();
    public static string Resumir(string texto) => texto.Trim();
}
