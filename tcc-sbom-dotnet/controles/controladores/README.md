# TCC: ações de controllers como pontos de entrada

Controle sintético em ASP.NET Core/.NET 8. A API de teste tem dois controllers
e uma biblioteca local de texto. Não contém advisories reais nem dependências
NuGet externas. Este experimento complementa o piloto de `callvirt`.

## Reproduzir

Com SDK .NET 8, abra um terminal nesta pasta e execute:

```text
dotnet build Inspecao/Inspecao.csproj -c Release
dotnet run --project Inspecao/Inspecao.csproj -c Release --no-build
```

Execute **Inspecao**, não **ApiControle**. O build compila a API, mas a inspeção
não executa seu Main, não invoca as ações e não inicia servidor. A saída 0 indica
que a seleção e a classificação das duas ações conferem. O programa grava
`Resultados/controllers.csv`; o ZIP inclui uma execução de referência.

## Casos e critério

- **ComChamadaController.Ler:** rota de controle que referencia uma rotina concreta
  de instância e, por meio dela, o método benigno de formatação. Resultado esperado:
  **Alcançável**, com uma aresta `callvirt` para o método não virtual.
- **SemChamadaController.Ler:** usa outra rotina da mesma biblioteca.
  Resultado esperado: **Não alcançado no escopo**. Um método auxiliar anotado com
  `[NonAction]` referencia o formatador, mas não é chamado por Ler e não é uma
  raiz da análise.

Para identificar ações, o controle verifica metadados de controllers concretos
com `[ApiController]`, métodos públicos declarados com `[HttpGet]` e exclusão
de `[NonAction]`. O executor verifica que há exatamente as duas raízes previstas.
O percurso é separado por ação e limitado aos assemblies da API e da biblioteca
benigna. As ações são descobertas por metadados, não por inspeção de endpoints em
execução. Destinos fora do escopo não são percorridos.

O filtro não é uma implementação completa do roteamento do ASP.NET Core. Não
abrange, por exemplo, roteamento convencional, Minimal APIs, filtros, regras
de DI, despacho virtual ou execução dinâmica em geral. Não mede a alcançabilidade
dos avisos do Target, do TaskFlow ou do eShopOnWeb.

Referências: [roteamento de controllers](https://learn.microsoft.com/pt-br/aspnet/core/mvc/controllers/routing)
e [NonActionAttribute](https://learn.microsoft.com/pt-br/dotnet/api/microsoft.aspnetcore.mvc.nonactionattribute).
