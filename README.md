# Heavy Rain — Tradução PT-BR (fã)

Tradução não oficial para **português do Brasil** do [Heavy Rain](https://store.steampowered.com/app/960910/Heavy_Rain/), da Quantic Dream.

O jogo só vem com português de Portugal. Esta tradução adapta todos os textos para o português do Brasil: "tu" vira "você", "estou a fazer" vira "estou fazendo", "rato" vira "mouse", "miúdo" vira "garoto" e assim por diante.

Compatível com a **versão da Steam** (Windows).

## O que está traduzido

- Todas as legendas e diálogos (mais de 3.500 falas)
- Pensamentos e escolhas que aparecem na tela
- Menus, opções, menu de pausa, tutoriais e avisos
- Nome do idioma na seleção: **PT (BRASIL)**

Cada frase precisa caber no espaço da frase original do jogo. Por isso algumas falas foram um pouco resumidas.

## Download

Baixe o arquivo `HeavyRain-PTBR.zip` na aba **[Releases](../../releases)**.

## Como instalar

1. Extraia a pasta `HeavyRain-PTBR` (o jeito mais fácil é dentro da pasta do jogo: Steam → botão direito no Heavy Rain → Gerenciar → Ver arquivos locais).
2. Feche o jogo.
3. Dê dois cliques em `INSTALAR.bat` e espere terminar (leva alguns minutos).
4. Abra o Heavy Rain pela Steam e escolha o idioma **PT (BRASIL)**.

O instalador:
- acha a pasta do jogo sozinho;
- confere se os arquivos são os originais da Steam;
- não apaga nem sobrescreve nada do jogo: os textos novos são gravados no fim dos arquivos de dados e os índices originais ficam guardados em `_backup_traducao`;
- precisa de uns 2,5 GB livres no disco do jogo;
- não mexe no seu save.

## Como remover

Dê dois cliques em `DESINSTALAR.bat`, ou use na Steam: Propriedades → Arquivos instalados → Verificar integridade dos arquivos.

## Problemas comuns

| Problema | Solução |
|---|---|
| "Os arquivos do jogo não são os originais esperados" | Verifique a integridade dos arquivos na Steam e rode o instalador de novo. Se o jogo foi atualizado, aguarde uma versão nova da tradução. |
| O Windows avisou sobre o `.bat` | "Mais informações" → "Executar assim mesmo". O `.bat` só chama `arquivos/instalar.ps1`, que dá pra ler no Bloco de Notas. |
| A tradução sumiu | Uma atualização ou verificação da Steam devolveu os arquivos originais. Rode o `INSTALAR.bat` de novo. |

## Como funciona

Os textos do Heavy Rain ficam em recursos compactados dentro dos arquivos `BigFile_WIN` e `GameData_WIN`. O instalador:

- lê cada recurso original, confere se é o esperado e descompacta;
- troca só os textos em português pelos traduzidos (`heavyrain-ptbr.patch` guarda apenas os textos novos e onde cada um vai);
- compacta de novo, grava no fim do arquivo de dados e aponta os índices (`.idx`, `.idm`, `.dbg`) para a versão nova.

O código do instalador está em `arquivos/instalar.ps1` e `arquivos/HRPatch.cs`.

Este repositório **não contém o jogo** nem arquivos do jogo.

## Créditos

- Jogo: **Quantic Dream**. Todos os direitos do jogo pertencem a eles. [Compre o jogo na Steam](https://store.steampowered.com/app/960910/Heavy_Rain/).
- Tradução: **[Renan](https://steamcommunity.com/id/_renan/)**, a partir das legendas oficiais em português de Portugal.

Achou um erro de tradução ou um texto cortado? Abra uma *issue* com um print e o ponto do jogo.
