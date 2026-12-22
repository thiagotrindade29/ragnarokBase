# Relatório de testes: Guerreiro e equipamentos (2026-12-22)

Unity 6000.7.1f1, Windows, Intel HD Graphics 4000. Ramo `guerreiro-inicial`, criado a partir de `progressao-personagem` (`dd74d1b`).

## Por fase

| Fase | Conteúdo | Resultado |
|---|---|---|
| A e B | Referência, classes, atributos, gravação v2 | 68 de 68 de edição; 9 de 9 jogados de progressão |
| C | Personagem e troca de aparência | 24 de 24 de projeto; cena real conferida |
| D | Seis lugares, seis peças, migração | 46 de 46 de regras |
| E | Janela do personagem e comparação | 12 de 12 jogados de progressão |
| F | Balanceamento e jogador automático | 4 de 4 simulações; 1 de 1 na cena |

## Final

| Verificação | Resultado |
|---|---|
| Suíte completa no Editor | 124 de 124, Console sem erros |
| Testes jogados em um executável Windows de teste | 37 de 37: 36 na rodada completa; o que falhou foi corrigido e passou ao ser repetido sozinho |
| Build final aberta com um arquivo da versão 1 | Migrou sem perdas; a cópia `.v1` ficou idêntica ao original |
| Mesma build reaberta | Progresso mantido |
| Progresso real do jogador durante os testes | Não foi alterado |
| Resoluções reais no Editor | 1024x768, 1600x900 e 1920x1080: nada cortado nem sobreposto |

## Critérios de aceite

| Critério | Como foi verificado |
|---|---|
| Aparência própria, 8 direções e 6 animações | `GuerreiroTocaTudoNasOitoDirecoesEMostraOEscudo` (cena) e `HeroiTemAsSeisAnimacoesEmOitoDirecoes` |
| Mesma escala e pivô do protagonista atual | `GuerreiroTemEscalaEPivoDoProtagonista` |
| Classe em dados | `classes.json` |
| Atributos influenciam o combate | `CadaAtributoAtivoMudaOResultadoDaLuta` |
| Jogador distribui pontos | `PontosDistribuidosPelaJanelaMudamOCombateEFicamGravados` (cena) |
| Requisitos de nível e classe | `EquipamentoAcimaDoNivelERecusadoNaInterface` (cena), `ClasseErradaERecusadaSemMexerEmNada` |
| Nada some nem se duplica | `OperacoesAleatoriasNaoCriamNemPerdemPecas`: 5 mil operações, com gravação no meio |
| Duas mãos, para o futuro | `ArmaDeDuasMaosTiraOEscudoEViceVersa`, com uma arma só de teste |
| Arquivos antigos migram | `ArquivoDaVersao1EMigradoSemPerdas`, `CopiaDaVersao1TambemEMigrada` e a build |
| Progressão até o nível 10 | Simulação; do 1 ao 3 também na cena. Ver [relatorio_balanceamento.md](relatorio_balanceamento.md) |

Testes antigos foram adaptados onde o contrato mudou: os números do herói agora vêm da classe, e a versão da gravação passou de 1 para 2. Nenhum foi removido.

## Problemas encontrados e corrigidos

- `PlayerLook.Reset` tem um nome que a Unity reserva e gerava erro ao montar as cenas: renomeado.
- A simulação só previa lutas de um contra um. O jogador automático morreu para Espinhaços em grupo, e o modelo foi corrigido.
- A primeira captura em 1024x768 estava só esticada. Foi refeita com a resolução real.
- No executável, o jogador automático chegava ao nível 3 e falhava ao gravar as anotações em uma pasta que só existe no Editor. Só o teste mudou; a build final não foi afetada.

## Não verificado

- Do nível 3 ao 10 na cena real: só simulado.
- Mouse e teclado físicos: os testes usam entrada simulada.
- O log da build ainda mostra `Failed to create ID3D11Fence`, um aviso da placa de vídeo que já ocorria nas etapas anteriores.

## Depois da aprovação do visual

O Guerreiro virou o protagonista padrão e o botão de experimentar saiu da janela do personagem.

| Verificação | Resultado |
|---|---|
| Testes de edição | 87 de 87 |
| Testes jogados no Editor, em três blocos | 37 de 37, Console sem erros |
| Build refeita e aberta | Roda, sem erro novo no log |

O Unity Editor caiu uma vez durante a primeira rodada, com violação de memória dentro da `Unity.dll`. A causa não foi identificada. Não se repetiu ao rodar em blocos.

## Com a recuperação do protagonista anterior

| Verificação | Resultado |
|---|---|
| Suíte completa no Editor | 125 de 125, Console sem erros |
| Testes jogados em executável Windows | 38 de 38 |
| Build aberta com `-protagonista-anterior` | Mostra o protagonista anterior |
| Mesma build e mesmo progresso, sem a opção | Mostra o Guerreiro |
| Arquivo da versão 1 aberto na build | Migrou sem perdas; a cópia `.v1` ficou idêntica |
| Câmera afastada, 1600x900 | Legível na terra, na grama e na pedra; copas e telhados ainda podem cobrir o personagem |
