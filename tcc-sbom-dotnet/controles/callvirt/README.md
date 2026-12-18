# TCC: validação de callvirt em controles sintéticos

Extensão do piloto de cinco configurações. As sete configurações são do mesmo aplicativo
C#/.NET 8 e usam a mesma biblioteca local de formatação de texto. O alerta SIM-TCC-001 é
fictício. Não há pacote vulnerável, ataque ou ligação com os avisos reais dos três repositórios.

## Reproduzir

Use o SDK .NET 8. Abra o PowerShell ou terminal na pasta que contém este README.

```text
dotnet --version
dotnet pack Biblioteca/Biblioteca.csproj -c Release -o feed
dotnet run --project Piloto/Piloto.csproj
dotnet run --project Piloto/Piloto.csproj -- --politica-original
```

As saídas ficam em `resultados/` e `resultados-politica-original/`. Compare a coluna
`analise_por_alcancabilidade` de cada CSV e a coluna `evidencia`. A verificação exige
não apenas a classe correta, mas também evidência de que o opcode `callvirt` foi
encontrado nos dois controles novos. Um retorno diferente de zero indica divergência
ou erro de execução. A opção de comparação reproduz a regra original de tratamento de
`callvirt` no mesmo executor; não é uma reexecução histórica dos CSVs antigos.

**A auditoria NuGet foi desativada somente para o aplicativo sintético**, que usa um
feed local e o alerta fictício. Não copie essa configuração para aplicações reais.

## O que muda

| Controle | Regra original | Regra ajustada |
| --- | --- | --- |
| CallvirtInstancia: receptor concreto e método não virtual | Inconclusivo | Alcançável |
| CallvirtInterface: duas implementações; seleção em execução | Inconclusivo | Inconclusivo |

A regra nova segue `callvirt` apenas quando o token resolve para um método de
instância concreto e não virtual cujo tipo declarador não é uma interface.
O grafo continua limitado ao aplicativo e à biblioteca benigna do piloto.
Chamadas de interface ou virtuais, delegates e destinos não resolvidos não são
tratados como conclusivos. A inspeção estática não chama os métodos.

## Verificação funcional separada

```text
dotnet run --project App/App.csproj -c CallvirtInstancia
dotnet run --project App/App.csproj -c CallvirtInterface
dotnet run --project App/App.csproj -c CallvirtInterface -- outro
```

As duas primeiras chamadas usam o formatador benigno; a última escolhe a segunda
implementação, que usa a rotina de resumo. Essa verificação funcional demonstra
o comportamento dessas execuções específicas e não altera a classe estática da
chamada de interface.

## Como reportar

A alteração foi verificada com cenários controlados. Não demonstra cobertura de todos
os tipos de chamada virtual, nem alcançabilidade em TaskFlow, Target.TestePratico ou
eShopOnWeb. Não combine a contagem dos sete controles com os números da auditoria
NuGet em aplicações reais. Os cinco controles originais continuam identificáveis e
não devem ser apresentados como cinco aplicações independentes.
