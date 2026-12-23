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
| Executável novo: abre como Ardelume, carrega o progresso e fecha normalmente | OK |
| Testes da cópia do progresso | 7 de 7 |
| Campos do Sul com o Guerreiro novo | Luta gravada antes da última direção da queda (sudeste) entrar; falta ver essa direção em jogo |

## Como abrir

Abra `Build/Windows/Ardelume.exe`. É a versão de 2026-12-23, com estas mudanças. A versão antiga (`Solverde.exe`) foi substituída.

Na primeira abertura, o jogo copia o seu progresso para a pasta do nome novo e avisa na tela. O arquivo original fica guardado, sem alteração. Já foi conferido com o Guerreiro nível 9.

O que você comprar, vender ou refinar nesse teste fica gravado no seu progresso. Pelo Play do Unity, o jogo usa outro arquivo, separado.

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

## Resultado do primeiro teste do responsável (2026-12-23)

- Ataque aos monstros, itens caídos e caminhada pela cidade: **OK**.
- Morrer e voltar à cidade: **o jogo congelou.** O progresso já estava gravado, no nível 10.

**Causa provável:** o cálculo que afasta as placas dos NPCs podia repetir para sempre quando duas se encostavam, por arredondamento. Numa simulação com 200 mil posições, 23.510 (cerca de 12%) ficariam presas. Podia acontecer em qualquer momento na cidade, não só ao morrer.

**Correção:** em `Paint.cs`, o cálculo só repete se a placa subiu de verdade. Teste novo com 80 mil posições, teste de queda e 12 voltas seguidas à cidade no Unity: OK. O executável corrigido abre e responde; a queda nele ainda precisa ser repetida pelo responsável.

**Segundo teste do responsável (2026-12-23):** com o executável corrigido, "Deu certo".
