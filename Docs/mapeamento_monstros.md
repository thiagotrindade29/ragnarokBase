# Mapeamento de monstros e avaliação dos Campos do Sul

Parte da [auditoria](referencia_bancos_dados.md). A primeira metade resume a referência; a segunda avalia as nossas quatro criaturas. **Nenhum valor do jogo foi mudado.**

## Conclusões

- **O Basatú está no lugar certo.** Com peças compradas, é justo do nível 5 ao 10. A caça recomendada é do 6 ao 9, com o nível 7 como centro.
- **Manter os 92 de experiência.** Com 72, ele deixa de fazer diferença. Com 102, os níveis 5 a 8 ficam 22% mais curtos do que sem ele.
- **Nenhuma mudança na curva é necessária.** Um nível entre o 5 e o 8 pede de 10 a 18 vitórias na melhor caça e leva cerca de 4 minutos.
- **O ponto fraco é o risco baixo.** Nas 30 carreiras simuladas não houve nenhuma queda entre os níveis 5 e 8. Com o melhor equipamento, até o Basatú fica fácil a partir do 6.

## O que existe na referência

| | `re` | `pre-re` |
|---|---|---|
| Monstros no banco | 2.675 | 1.004 |
| Selvagens, com experiência e sem chefes | 664 | 407 |
| Linhas de habilidade de monstro | 14.449 | 5.494 |
| Mapas de campo com monstros | 137 | 144 |
| Mapas de masmorra com monstros | 212 | 150 |

### Campos relevantes

| Grupo | Para que serve | No Ardelume (`combat.json`) | Situação |
|---|---|---|---|
| Nível | Organiza regiões, exp e quedas | — | **Falta.** Proposta abaixo |
| Vida, ataque e defesa | Duração e perigo da luta | `maxHp`, `attack`, `defense` | Existe |
| Seis atributos | Geram acerto, esquiva e crítico | `accuracy`, `evasion`, `critical` | Existe, direto no resultado |
| Experiência de nível e de profissão | Progressão | `exp` | Existe, uma só |
| Alcance, visão e perseguição | Quando ataca e quando desiste | `range`, `sight`, `leash` | Existe |
| Velocidade e tempo entre golpes | Ritmo | `speed`, `interval` | Existe |
| Comportamento | Passivo, agressivo, ajuda, recolhe itens, imóvel | `aggressive` | Existe em parte |
| Tamanho, raça e elemento | Vantagens e fraquezas | — | Etapa 4 do [plano](plano_sistemas.md) |
| Classe de chefe e prêmios | Monstros especiais | — | Etapa 5 |
| Quedas | Item e chance | `loot` | Existe |

A referência monta o comportamento somando características simples: atacar quem se aproxima, chamar os iguais, trocar de alvo, recolher itens, reagir a quem conjura magia. É um bom modelo para dar personalidade sem criar um código por monstro.

## Relações encontradas

### Nível, vida e experiência

Medianas da `pre-re`, em relação à faixa 1 a 5.

| Faixa de nível | Vida | Exp por ponto de vida | Agressivos |
|---|---|---|---|
| 1 a 5 | 1× | 1× | 0% |
| 6 a 10 | 2× | 2,2× | 11% |
| 11 a 20 | 8× | 3,1× | 24% |
| 21 a 30 | 20× | 4,3× | 51% |
| 31 a 45 | 50× | 5,9× | 69% |

1. **A recompensa por ponto de vida cresce com o nível.** Na `re` acontece o contrário: a exp dos monstros iniciais foi muito aumentada.
2. **O perigo entra aos poucos.** Os primeiros monstros não atacam; a metade só passa a atacar depois do nível 20.
3. **Agressivo não paga muito mais.** Do nível 11 ao 30, a diferença por ponto de vida é de cerca de 10%.
4. **Vida alta não garante recompensa.** Na `pre-re`, monstros com 40% mais vida que os pares pagam perto da metade por ponto de vida.

### Regiões

| Mediana por mapa | Campo `pre-re` | Campo `re` | Masmorra `pre-re` | Campos do Sul |
|---|---|---|---|---|
| Espécies | 4 | 3 | 4 a 5 | 4 |
| Monstros | 130 | 210 | 113 | 21, em mapa bem menor |
| Espécie mais comum | 46% | 65% | 44% | 43% (Brotolho) |
| Diferença de nível no mapa | 26 | 8 | 22 | 6, pela proposta abaixo |

Nos campos iniciais da `pre-re`, com média até o nível 15, a diferença de nível é 9 e, em geral, nenhum monstro é agressivo. O nosso campo tem 38% de agressivos, mas eles ficam em áreas próprias, longe da entrada.

### Quedas

| | `pre-re` | `re` | Ardelume |
|---|---|---|---|
| Itens na lista de cada monstro | 8 | 8 | 3 ou 4 |
| Maior chance da lista | 50% | 25% | 60% a 80% |
| Material comum | 10% | 5% | 8% a 80% |
| Equipamento | 0,05% | 0,05% | 3% |
| Carta | 0,01% | 0,01% | Não existe |

A referência conta com milhares de vitórias e com o comércio entre jogadores. Nós contamos com dezenas de vitórias por nível. As nossas chances altas são uma escolha certa para este tamanho de jogo.

---

# Avaliação dos Campos do Sul

Simulação com as regras e os dados reais do jogo, em 2026-12-22. "Inicial" é a espada de treino; "comprado" é o que o jogador simulado consegue ter naquele nível; "melhor" é a melhor peça que o nível permite usar.

## As quatro criaturas

| | Brotolho | Musgorra | Espinhaço | Basatú |
|---|---|---|---|---|
| Vida | 48 | 110 | 84 | 185 |
| Ataque / defesa | 9 / 1 | 14 / 7 | 18 / 3 | 28 / 10 |
| Precisão / esquiva | 4 / 4 | 6 / 0 | 14 / 9 | 18 / 6 |
| Intervalo entre golpes | 1,6 s | 2,0 s | 1,4 s | 1,8 s |
| Experiência | 12 | 32 | 38 | 92 |
| Exp por ponto de vida | 0,25 | 0,29 | 0,45 | 0,50 |
| Exp por segundo de luta, nível 7 | 15 | 15 | 25 | 22 |
| Comportamento | Passivo | Passivo | Agressivo | Territorial |
| Papel | Aprender a lutar | Luta longa e segura | Rápido e perigoso | Lento, resistente e forte |

Cada uma tem um papel. A defesa do Basatú faz a luta render um pouco menos por segundo que a do Espinhaço. O que o põe à frente é andar menos entre uma vitória e outra.

## Faixa de dificuldade proposta

A medida é a **parte da vida perdida em uma luta, sem poção**:

| Classificação | Vida perdida |
|---|---|
| Fácil | menos de 8% |
| Justo | de 8% a 35% |
| Arriscado | mais de 35% |
| Mortal | o jogador perde mais de 3 em cada 100 lutas |

| Monstro | Equipamento | Nv 1 | Nv 2 | Nv 3 | Nv 4 | Nv 5 | Nv 6 | Nv 7 | Nv 8 | Nv 9 | Nv 10 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Brotolho | inicial | fácil 7% | fácil 6% | fácil 4% | fácil 2% | fácil 2% | fácil 1% | fácil 1% | fácil 1% | fácil 1% | fácil 0% |
| Brotolho | comprado | fácil 7% | fácil 6% | fácil 4% | fácil 1% | fácil 1% | fácil 0% | fácil 0% | fácil 0% | fácil 0% | fácil 0% |
| Brotolho | melhor | fácil 7% | fácil 1% | fácil 1% | fácil 1% | fácil 0% | fácil 0% | fácil 0% | fácil 0% | fácil 0% | fácil 0% |
| Musgorra | inicial | justo 29% | justo 23% | justo 15% | justo 12% | justo 8% | fácil 7% | fácil 5% | fácil 5% | fácil 4% | fácil 2% |
| Musgorra | comprado | justo 29% | justo 23% | justo 15% | fácil 8% | fácil 3% | fácil 2% | fácil 1% | fácil 1% | fácil 0% | fácil 0% |
| Musgorra | melhor | justo 29% | fácil 6% | fácil 2% | fácil 2% | fácil 1% | fácil 1% | fácil 1% | fácil 0% | fácil 0% | fácil 0% |
| Espinhaço | inicial | arriscado 45% | justo 32% | justo 22% | justo 18% | justo 14% | justo 12% | justo 10% | justo 8% | fácil 7% | fácil 6% |
| Espinhaço | comprado | arriscado 45% | justo 32% | justo 22% | justo 13% | justo 8% | fácil 6% | fácil 4% | fácil 3% | fácil 1% | fácil 1% |
| Espinhaço | melhor | arriscado 45% | justo 14% | fácil 7% | fácil 7% | fácil 2% | fácil 1% | fácil 1% | fácil 1% | fácil 1% | fácil 1% |
| Basatú | inicial | mortal 100% | mortal 98% | mortal 87% | arriscado 68% | arriscado 51% | arriscado 39% | justo 31% | justo 26% | justo 22% | justo 19% |
| Basatú | comprado | mortal 100% | mortal 98% | mortal 87% | arriscado 57% | justo 35% | justo 26% | justo 17% | justo 13% | justo 9% | justo 8% |
| Basatú | melhor | mortal 100% | arriscado 56% | justo 34% | justo 25% | justo 11% | fácil 6% | fácil 4% | fácil 2% | fácil 2% | fácil 2% |

| Monstro | Nível proposto | Caça recomendada | Situação atual |
|---|---|---|---|
| Brotolho | 1 | 1 a 2 | Adequado |
| Musgorra | 3 | 1 a 3 | Adequado; no nível 1 já é justo |
| Espinhaço | 5 | 3 a 6 | Adequado; arriscado no nível 1 |
| Basatú | 7 | 6 a 9 | Adequado; mortal até o nível 3 |

O nível proposto ainda não existe no jogo. Seria só informação para o jogador, sem efeito nas regras. O equipamento pesa tanto quanto o nível: no nível 5, o Basatú vai de arriscado a justo conforme as peças.

## Experiência recebida do nível 5 ao 8

Um monstro por vez, peças compradas, sem poção. O tempo inclui andar, recolher e descansar, mas não a espera pelo retorno do monstro.

| Nível | Monstro | Exp por vitória | Parte do nível | Vitórias para subir | Exp/min | Tempo para subir | Luta | Vida perdida |
|---|---|---|---|---|---|---|---|---|
| 5 | Brotolho | 12 | 1,8% | 56 | 122 | 5 min 30 s | 1,0 s | 1% |
| 5 | Musgorra | 32 | 4,8% | 21 | 196 | 3 min 25 s | 3,6 s | 3% |
| 5 | Espinhaço | 38 | 5,7% | 18 | 226 | 2 min 57 s | 2,4 s | 8% |
| 5 | Basatú | 92 | 13,7% | 8 | 214 | 3 min 07 s | 7,3 s | 37% |
| 6 | Brotolho | 12 | 1,4% | 74 | 125 | 7 min 02 s | 0,9 s | 1% |
| 6 | Musgorra | 32 | 3,6% | 28 | 216 | 4 min 05 s | 3,1 s | 2% |
| 6 | Espinhaço | 38 | 4,3% | 24 | 257 | 3 min 26 s | 1,8 s | 6% |
| 6 | Basatú | 92 | 10,4% | 10 | 273 | 3 min 13 s | 6,0 s | 27% |
| 7 | Brotolho | 12 | 1,1% | 93 | 130 | 8 min 34 s | 0,8 s | 0% |
| 7 | Musgorra | 32 | 2,9% | 35 | 251 | 4 min 26 s | 2,2 s | 1% |
| 7 | Espinhaço | 38 | 3,4% | 30 | 289 | 3 min 50 s | 1,5 s | 5% |
| 7 | Basatú | 92 | 8,3% | 13 | 358 | 3 min 06 s | 4,1 s | 19% |
| 8 | Brotolho | 12 | 0,9% | 114 | 141 | 9 min 37 s | 0,6 s | 0% |
| 8 | Musgorra | 32 | 2,4% | 43 | 281 | 4 min 49 s | 1,8 s | 1% |
| 8 | Espinhaço | 38 | 2,8% | 36 | 332 | 4 min 05 s | 1,2 s | 3% |
| 8 | Basatú | 92 | 6,8% | 15 | 403 | 3 min 22 s | 3,9 s | 14% |

- O nível 5 ainda pertence ao Espinhaço. A troca acontece no 6, sem salto.
- A caça antiga perde valor sozinha: no nível 8, o Brotolho rende um terço do Basatú. **Não precisamos de uma penalidade por diferença de nível.**
- Do nível 5 ao 8, um monstro mediano do mesmo nível pede de 8 a 19 vitórias por nível na `pre-re` e de 21 a 29 na `re`. A nossa melhor caça pede de 10 a 18.

## E se a recompensa do Basatú fosse outra?

Trinta carreiras simuladas por linha, com retorno dos monstros, compras, poções e viagens. A troca foi feita só na memória do teste.

| Exp do Basatú | Nível 5 | Nível 6 | Nível 7 | Nível 8 | Do 5 ao 9 | Mais rápida e mais lenta | Derrotas do 5 ao 8 |
|---|---|---|---|---|---|---|---|
| 72 | 3 min 58 s | 4 min 32 s | 4 min 40 s | 4 min 50 s | 18 min 01 s | 16 min 46 s a 19 min 09 s | 0,00 |
| 82 | 3 min 54 s | 4 min 01 s | 4 min 18 s | 4 min 12 s | 16 min 26 s | 14 min 15 s a 18 min 10 s | 0,00 |
| 92 (atual) | 3 min 48 s | 3 min 37 s | 3 min 51 s | 4 min 13 s | 15 min 30 s | 13 min 20 s a 17 min 05 s | 0,00 |
| 102 | 3 min 29 s | 3 min 10 s | 3 min 32 s | 3 min 50 s | 14 min 02 s | 11 min 06 s a 15 min 33 s | 0,00 |

Sem o Basatú, o mesmo trecho levava 18 min 00 s.

| Exp | Efeito no trecho | Leitura |
|---|---|---|
| 72 | nenhum | O Basatú vira enfeite |
| 82 | 9% mais curto | Ainda melhora, mas o nível 7 quase não muda |
| **92** | 14% mais curto | Corrige a lentidão dos níveis 6 e 7, que era o objetivo |
| 102 | 22% mais curto | Rápido demais para um campo só |

## Recomendações

| Recomendação | Muda o jogo? | Depende de você |
|---|---|---|
| Manter curva, atributos e os 92 de exp do Basatú | Não | — |
| Mostrar o nível de cada monstro, com cor conforme o perigo | Só a tela | Sim |
| Não juntar dois Basatús no mesmo lugar | Não | — |
| Dar uso ao basalto e ao núcleo, pelo refino | Sim | Feito, ver [refino.md](refino.md) |
| Criar perigo com reações do monstro, não com mais vida | Sim | Sim; depois das habilidades |
| Rever a defesa fixa antes do nível 12 | Sim | Sim; com novas simulações |

Sobre dois Basatús: no nível 7 eles tiram 56% da vida e causam cerca de 14 quedas por hora. Hoje cada um guarda o próprio território.

## Limites desta análise

- São simulações. A conferência na cena real existe para o nível 7, por alguns minutos, e está no [relatório de balanceamento](relatorio_balanceamento.md). Uma carreira inteira ainda não foi jogada por uma pessoa.
- O jogador simulado escolhe sempre a melhor caça e não se distrai. Uma pessoa leva mais tempo.
- "Comprado" usa uma carreira como amostra; "e se fosse outra" usa trinta.
- Na `pre-re`, as faixas iniciais têm poucos monstros (14 e 9). Servem como indício, não como regra.

Para refazer, no Test Runner do Unity: `BalanceTests.FaixaDeDificuldadeEExperienciaDosNiveis5A8` e, só quando pedido, `BalanceTests.RitmoDosNiveis5A8ComOutrasRecompensasDoBasatu`, que leva cerca de 30 segundos.
