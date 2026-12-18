# TCC: auditoria de dependências NuGet em três projetos .NET

Data: 17/12/2026. Linux x86_64, .NET SDK 8.0.428, origem nuget.org.
Cada linha de resumo corresponde a um projeto de entrada e ao seu grafo de dependências.
Os commits completos e caminhos estão em `resumo.csv`. As cópias dos relatórios JSON têm os caminhos absolutos locais convertidos em caminhos relativos.

## Repositórios
- https://github.com/GmStarof/TaskFlow
- https://github.com/GmStarof/Target.TestePratico
- https://github.com/dotnet-architecture/eShopOnWeb

## Como a coleta foi feita
Em cópias locais, nos commits da tabela, sem mudar versões:
1. Restaurar o projeto indicado em `projeto`: `dotnet restore <projeto> -p:NuGetAudit=true -p:NuGetAuditMode=all`. Na coleta foi usado um NuGet.Config temporário com a fonte pública nuget.org.
2. Gerar o relatório: `dotnet list <projeto> package --vulnerable --include-transitive --format json`.
3. Contar combinações distintas de identificador de pacote, versão resolvida e URL do aviso, separando dependências diretas e transitivas. Conferir os pares pacote–versão no `project.assets.json` gerado na restauração.

[A documentação da Microsoft](https://learn.microsoft.com/pt-br/nuget/concepts/auditing-packages) explica a diferença entre auditar um pacote e confirmar impacto na aplicação. A base de avisos é atualizada, então os números podem mudar em novas execuções.

## Limites
Essa etapa verificou avisos reais por pacote e versão. Não houve execução das aplicações, avaliação de explorabilidade ou análise de alcançabilidade dos avisos reais. “Não avaliada” não significa “inconclusiva após análise”, “não alcançada” ou “segura”. O piloto simulado deve ser mantido separado. Este pacote não publica nem redistribui o código dos repositórios.
