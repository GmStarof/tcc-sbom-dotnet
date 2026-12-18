# Piloto ampliado: SBOM e alcançabilidade em .NET

Cinco configurações de um mesmo aplicativo C# com o pacote NuGet local `PilotoTcc.Texto 1.0.0`. O alerta `SIM-TCC-001` é fictício e aponta para um método benigno de formatação de texto. Não há pacote vulnerável, CVE, exploração ou alvo externo.

## Rodar no Windows

Extraia o ZIP e abra PowerShell na pasta que contém este README. Use um SDK .NET 8. O feed NuGet do piloto é local; não precisa de banco, Docker ou login.

```powershell
dotnet --list-sdks
dotnet pack .\Biblioteca\Biblioteca.csproj -c Release -o feed
dotnet run --project .\Piloto\Piloto.csproj
```

O executor compila as cinco configurações e grava `resultados/comparacao.csv` e cinco SBOMs CycloneDX em `resultados/<cenário>/sbom.cdx.json`. O CSV usa UTF-8 e separador ponto e vírgula. Código de saída 0 significa que todas as classificações observadas conferem com as previstas; 1 indica erro ou divergência. Mantenha o CSV original, inclusive se houver divergência.

Para conferir separadamente que o aplicativo via delegate chama o formatador benigno durante a execução:

```powershell
dotnet run --project .\App\App.csproj -c ChamadaPorDelegate
```

Nesse teste funcional, a saída esperada começa com `Completo:`. Esse teste é separado da inspeção estática. Para checar a igualdade dos inventários, rode `Get-ChildItem .\resultados -Recurse -Filter sbom.cdx.json | Get-FileHash` e compare os hashes.

## Previsões antes da execução

| Configuração | Comportamento | Pacote/versão | Alcançabilidade esperada |
| --- | --- | --- | --- |
| ComChamada | Chama o método marcado a partir da rotina da aplicação. | Sinalizado | Alcançável |
| SemChamada | Chama outro método do mesmo pacote. | Sinalizado | Não alcançado |
| ChamadaEncadeada | Atinge o método marcado passando por rotinas intermediárias. | Sinalizado | Alcançável |
| MetodoNaoInvocado | O método marcado aparece em uma rotina compilada, mas o fluxo de entrada não chama essa rotina. | Sinalizado | Não alcançado |
| ChamadaPorDelegate | A chamada passa por um delegate, mecanismo que este analisador não resolve. | Sinalizado | Inconclusivo |

São cinco cenários sintéticos, não cinco sistemas independentes. Registre o sistema operacional e `dotnet --version` da execução que for reportar. A duração no CSV é observacional, exclui a compilação e não é benchmark. Não use este piloto para concluir sobre segurança, explorabilidade ou compatibilidade com .NET Framework 4.5. A auditoria NuGet foi desativada apenas para o aplicativo sintético com feed exclusivamente local e alerta fictício; não reutilize essa configuração em aplicações reais.
