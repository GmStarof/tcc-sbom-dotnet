# SBOM e análise estática de alcançabilidade em aplicações .NET

Material de reprodução do Trabalho de Conclusão de Curso de Guilherme Mateus Coelho da Silva, Ciência da Computação, UniCarioca (2026).

## Piloto controlado

O piloto tem cinco configurações do mesmo aplicativo e usa o pacote local `PilotoTcc.Texto 1.0.0`. O alerta `SIM-TCC-001` é fictício e aponta para um método benigno de formatação de texto.

Com o SDK .NET 8, execute na raiz deste repositório:

```sh
cd piloto
dotnet pack Biblioteca/Biblioteca.csproj -c Release -o feed
dotnet run --project Piloto/Piloto.csproj
```

A saída está em `piloto/resultados/comparacao.csv`, com os inventários em subpastas. Os registros do estudo estão em [Linux](piloto/evidencia-linux/comparacao.csv) e [Windows](piloto/evidencia-windows/comparacao.csv). Foram dois caminhos encontrados, dois não encontrados dentro do escopo e um caso inconclusivo. Veja as [instruções do piloto](piloto/README.md).

## Controles adicionais

- [Chamadas de instância e por interface](controles/callvirt/README.md): comparação entre duas regras do analisador.
- [Ações ASP.NET Core](controles/controladores/README.md): controle em API sintética, sem iniciar o servidor.
- [Cobertura no Target](resultados/cobertura_target.csv) e [controle com método de negócio](resultados/controle-target.csv): cinco ações declaradas e um caminho estático em quatro assemblies. O controle utilizou a revisão indicada no relatório de auditoria, com ajustes locais de compilação; não se afirma reprodução idêntica a partir de checkout limpo.
- [Referências nas DLLs](resultados/referencias): triagem de referências diretas, separada da análise de caminhos.

## Auditoria em projetos públicos

O [procedimento de auditoria](auditoria/LEIA-ME.md) contém os links públicos dos projetos analisados. Os commits exatos e caminhos dos projetos de entrada estão no [CSV de resumo](auditoria/resumo.csv), junto dos relatórios JSON preservados. A coleta de 17/12/2026 registrou 41 associações no TaskFlow, 4 no Target.API e 15 no eShopOnWeb. Cada associação representa uma combinação distinta de pacote, versão e aviso dentro do projeto auditado. Uma nova coleta pode ter resultados diferentes porque a base de avisos muda.

## Limites

Os resultados referentes a avisos reais registram auditoria por pacote e versão ou triagem de referências diretas. Não demonstram alcançabilidade de comportamento afetado, explorabilidade ou ausência de risco. O controle no Target usa um método de negócio, não um método vulnerável. Este repositório não redistribui o código-fonte das aplicações analisadas.
