using Microsoft.AspNetCore.Mvc;
using BibliotecaControle;
namespace ApiControle;

public static class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddControllers();
        builder.Services.AddSingleton<Normalizador>();
        var app = builder.Build();
        app.MapControllers();
        app.Run();
    }
}

public sealed class Normalizador
{
    public string Formatar(string texto) => Texto.Padronizar(texto);
}

[ApiController]
[Route("controle/com-chamada")]
public sealed class ComChamadaController(Normalizador normalizador) : ControllerBase
{
    [HttpGet]
    public string Ler() => normalizador.Formatar(" exemplo ");
}

[ApiController]
[Route("controle/sem-chamada")]
public sealed class SemChamadaController : ControllerBase
{
    [HttpGet]
    public string Ler() => Texto.Resumir(" exemplo ");

    // Mesmo com o método marcado no corpo, isto não é ação HTTP nem chamado por Ler.
    [NonAction]
    public string Auxiliar() => Texto.Padronizar(" exemplo ");
}
