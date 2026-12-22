# Relatório de testes: progressão do personagem (2026-12-22)

Unity 6000.7.1f1, Windows, 1600x900, Intel HD Graphics 4000. Ramo `progressao-personagem`.

## Fase 1: Git

| Momento | Ramo | Commit | Resultado |
|---|---|---|---|
| Antes do merge | `campo-combate` | `4feb698` | 57 de 57 |
| Depois do merge | `main` | `4feb698` | 57 de 57 |

O avanço de `main` foi feito antes destas duas rodadas. Como foi um avanço direto, os dois ramos têm o mesmo commit.
`cidade-aprovada` continua em `1dda428`. Não há repositório remoto e nada foi enviado.

## Fase 2: por módulo

| Módulo | Edição | Jogados no Editor |
|---|---|---|
| 1. Regras, contratos e gravação | 57 de 57 | |
| 2. Experiência, níveis, barra e efeito | (com o módulo 1) | 2 de 2 |
| 3. Drops e coleta | | 5 de 5 |
| 4. Mochila, equipamento e poções | | 7 de 7 |
| 5. Dinheiro e lojas | | 9 de 9 |

## Final

| Verificação | Resultado |
|---|---|
| Suíte completa no Editor | 91 de 91, Console sem erros |
| Testes jogados em um executável Windows de teste | 33 de 33 |
| Build final aberta e reaberta com um progresso de teste | Nível, moedas, espada e itens mantidos |
| Quadros por segundo no executável | Cidade 58,8 a 60; campo com 17 monstros 60 |

Depois da suíte completa só mudaram o isolamento dos testes e a opção `-progresso`. Com elas, foram repetidos os 58 testes de edição
e os 9 jogados de progressão no Editor, os 33 no executável de teste (33 de 33), e a build foi refeita.
Nessa última rodada, a pasta de progresso do jogador foi observada a cada segundo: nenhum teste gravou nela.

## Falhas encontradas e corrigidas

- Folhas e espinhos verdes sumiam na grama: os itens ganharam um halo.
- Ao terminar, os testes podiam gravar no arquivo real do jogador: agora ficam sempre em uma pasta temporária.
- Um teste de poção ignorava a recuperação natural de vida: o teste foi corrigido.

## Não verificado

- Partida longa: só o começo foi simulado (primeira espada); o ritmo até o nível 20 não foi testado.
- Mouse e teclado físicos: os testes usam entrada simulada.
- Queda de energia real durante a gravação: foram testados arquivos cortados, vazios e alterados.
- O log mostra `Failed to create ID3D11Fence` ao abrir, um aviso da placa de vídeo sem efeito visível. Já ocorria antes desta etapa.
