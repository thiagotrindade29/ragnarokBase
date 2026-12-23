# Relatório para teste de jogabilidade: Guerreiro novo e quatro moradores

Data: 2026-12-23. Ramo: `biblia-visual`. Não está na `main` nem no GitHub.

## O que mudou

- **Guerreiro:** arte nova em todas as animações (parado, andar, atacar, sofrer golpe, cair, habilidade), nas 8 direções, com escudo quando equipado.
- **Moradores novos:** guarda, ferreiro, quitandeira e maga.
- **Sem mudança:** regras de combate, preços, experiência, monstros, cenário e os outros sete NPCs.

## O que já foi testado

| Verificação | Resultado |
|---|---|
| Arquivos de arte (213 imagens, 77 objetos, 18 personagens) | OK, repetida antes de salvar |
| Testes do editor | 125 de 125 |
| Testes dentro do jogo | 54 de 55; o do refino falhou uma vez e passou ao ser repetido sozinho |
| Cidade rodando, com captura | Sem erros |
| Campos do Sul com o Guerreiro novo | Luta gravada antes da última direção da queda (sudeste) entrar; falta ver essa direção em jogo |

## Como abrir

1. Abra o projeto no Unity e a cena `Assets/Scenes/Solverde_City.unity`.
2. Aperte Play.

O `Build/Windows/Solverde.exe` é de 22/12 e **não** tem estas mudanças.

O jogo usa o seu progresso de verdade. Refinar, comprar e vender no teste ficam gravados.

## Roteiro (cerca de 10 minutos)

Marque OK ou escreva o que viu.

| # | O que fazer | O que esperar | Resultado |
|---|---|---|---|
| 1 | Ande em círculo pela praça | O Guerreiro vira nas 8 direções, sem tremer nem flutuar | |
| 2 | Aperte F1, F2, F3 e F4 na cidade | Ataque, habilidade, dano e queda | |
| 3 | Fale com o Guarda Bram, na escada da Guilda | Vira para você e conversa | |
| 4 | Fale com o Ferreiro Dorn, à esquerda da praça | Abre a forja; o refino funciona | |
| 5 | Fale com a Pípia, na banca "Frutas da estação" | Abre a loja de frutas; ela não cobre a banca | |
| 6 | Fale com a Sábia Nerith, em "Poções e ervas" | Abre a loja de poções | |
| 7 | Observe o Orvan (arte da maga), à direita da Guilda, por um minuto | A caminhada convence? Os pés parecem deslizar? | |
| 8 | Passe atrás de casas e árvores | O Guerreiro aparece por transparência | |
| 9 | Equipe e tire o escudo (tecla C) | O escudo aparece e some no braço | |
| 10 | Vá aos Campos do Sul e lute com um Brotolho | O golpe acerta no momento do impacto | |
| 11 | Use as habilidades 1 a 4 em combate | Animação e efeito juntos | |
| 12 | Deixe o Guerreiro cair em uma luta | A queda fica natural e ele acorda na praça | |
| 13 | Feche e abra o jogo | Nível, moedas e itens continuam iguais | |

## Já sabemos

- Os moradores novos movem só as pernas ao andar; braços, cabelo e roupa ficam parados.
- Os outros sete NPCs têm o desenho antigo, e a diferença aparece.
- Bram e Ilse usam o mesmo guarda; Pípia e Lís, a mesma quitandeira; Nerith e Orvan, a mesma maga.
