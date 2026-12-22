# Refino de equipamentos com o Dorn

Etapa 2 do [plano de sistemas](plano_sistemas.md), feita em 2026-12-22 no ramo `refino-equipamentos`. Testes: [relatorio_testes_refino.md](relatorio_testes_refino.md).

## Como funciona

Fale com o Ferreiro Dorn e clique em **Refinar peças**. Cada peça vai do grau +1 ao +5.

| Grau | Moedas | Material | Chance |
|---|---|---|---|
| +1 | 10 | 1 fragmento de basalto | Garantido |
| +2 | 20 | 2 fragmentos | Garantido |
| +3 | 50 | 3 fragmentos | 80% |
| +4 | 120 | 4 fragmentos e 1 núcleo mineral | 60% |
| +5 | 250 | 5 fragmentos e 1 núcleo mineral | 45% |

- **Falhar nunca quebra nem rebaixa a peça.** Perdem-se só as moedas e o material daquela tentativa.
- **A tela mostra tudo antes do clique:** ganho, material que você tem, preço e chance.
- **O grau não se perde ao trocar de peça.** O Dorn passa o grau da antiga para a nova, do mesmo lugar do corpo, por 5% do preço da nova. A antiga volta a ser comum.
- **Vender peça refinada pede confirmação.** O Dorn paga o preço da comum.
- Amuletos e a espada de treino não são refinados.

| Peça | Ganho por grau |
|---|---|
| Espada de ferro / de aço / Lâmina Clararrio | Ataque +2 / +3 / +4 |
| Colete de couro / Cota de malha / Peitoral Alvorecer | Vida +10 / +14 / +18 |
| Broquel de carvalho / Guarda-folha | Vida +6 / +9 |
| Elmo de vigia | Vida +7 |
| Botas de trilha | Esquiva +1 |

Proteções ganham vida, e não defesa. A defesa é subtraída de cada golpe: somada em cinco peças, ela poderia anular o dano dos monstros fracos.

Tudo é editável em `Assets/Resources/Data/items.json`: `refine` em cada peça e `refining` no fim do arquivo.

## Custo médio por peça, contando as falhas

| Até o grau | Moedas | Fragmentos | Núcleos | Basatús para juntar |
|---|---|---|---|---|
| +1 | 10 | 1,0 | 0,0 | 1 |
| +2 | 30 | 3,0 | 0,0 | 4 |
| +3 | 92 | 6,7 | 0,0 | 8 |
| +4 | 292 | 13,4 | 1,7 | 21 |
| +5 | 848 | 24,5 | 3,9 | 49 |

A última coluna é quantos Basatús, em média, deixam esse material. As cinco peças no +5 pedem cerca de 245 Basatús e 4.200 moedas: é um objetivo para depois do nível 9.

## Efeito no ritmo dos níveis 5 a 8

São 14 carreiras simuladas por estilo, com as regras reais do jogo. Todas voltam à cidade a cada 25 vitórias, para a comparação medir o refino e não o número de viagens. Por isso os tempos desta tabela não se comparam com os do [relatório das habilidades](habilidades_guerreiro.md).

| Estilo | Nível 5 | Nível 6 | Nível 7 | Nível 8 | Nível 9 | Do 5 ao 9 | Diferença | Derrotas | Tentativas (falhas) | Moedas no refino | Fragmentos usados | Vida / ataque / defesa no nível 9 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Sem refino | 2 min 30 s | 3 min 29 s | 2 min 57 s | 3 min 54 s | 3 min 55 s | 12 min 52 s | 0% | 0,00 | 0,0 (0,0) | 0 | 0,0 | 259 / 49,0 / 16,4 |
| Arma primeiro | 2 min 31 s | 3 min 27 s | 3 min 09 s | 4 min 03 s | 4 min 25 s | 13 min 12 s | 3% | 0,00 | 3,8 (0,0) | 77 | 6,0 | 264 / 47,5 / 13,4 |
| Proteção primeiro | 2 min 31 s | 3 min 29 s | 3 min 07 s | 4 min 03 s | 4 min 22 s | 13 min 12 s | 3% | 0,00 | 3,8 (0,0) | 77 | 6,0 | 272 / 45,5 / 13,4 |
| O que render mais por moeda | 2 min 32 s | 3 min 32 s | 2 min 51 s | 3 min 52 s | 3 min 42 s | 12 min 49 s | 0% | 0,00 | 3,7 (0,0) | 47 | 4,7 | 276 / 51,1 / 15,3 |

- Quem compara compra e refino antes de gastar anda no mesmo ritmo e chega ao nível 9 com um pouco mais de vida e ataque, e um pouco menos de defesa.
- Quem guarda todo o mineral, sem vender nada, demora 3% a mais, porque adia a compra de peças melhores.
- Ninguém foi derrotado. A curva de experiência, os monstros e os drops não mudaram.

**Limite da simulação:** o jogador simulado raramente passa do +2 antes do nível 9. Os graus +3 a +5 foram medidos em combate, na tabela abaixo, mas não em carreiras longas.

## Efeito no combate

Experiência por minuto, duração de cada luta, parte da vida perdida e quedas por hora:

| Nível | Situação | Peças no grau 0 | Tudo no +2 | Tudo no +3 | Tudo no +5 |
|---|---|---|---|---|---|
| 6 | 1 x Espinhaço | 320 exp/min, 1,3 s, 3%, 0,0 quedas/h | 344 exp/min, 1,1 s, 2%, 0,0 quedas/h | 356 exp/min, 1,0 s, 2%, 0,0 quedas/h | 374 exp/min, 0,9 s, 1%, 0,0 quedas/h |
| 6 | 1 x Basatú | 403 exp/min, 4,5 s, 14%, 0,0 quedas/h | 458 exp/min, 3,9 s, 10%, 0,0 quedas/h | 492 exp/min, 3,2 s, 10%, 0,0 quedas/h | 541 exp/min, 2,8 s, 7%, 0,0 quedas/h |
| 6 | 2 x Basatú | 423 exp/min, 9,3 s, 39%, 0,0 quedas/h | 495 exp/min, 8,4 s, 29%, 0,0 quedas/h | 524 exp/min, 8,0 s, 27%, 0,0 quedas/h | 592 exp/min, 7,1 s, 21%, 0,0 quedas/h |
| 7 | 1 x Espinhaço | 391 exp/min, 0,8 s, 1%, 0,0 quedas/h | 421 exp/min, 0,7 s, 1%, 0,0 quedas/h | 434 exp/min, 0,6 s, 1%, 0,0 quedas/h | 451 exp/min, 0,5 s, 0%, 0,0 quedas/h |
| 7 | 1 x Basatú | 553 exp/min, 2,6 s, 8%, 0,0 quedas/h | 607 exp/min, 2,4 s, 5%, 0,0 quedas/h | 650 exp/min, 2,2 s, 4%, 0,0 quedas/h | 700 exp/min, 1,9 s, 3%, 0,0 quedas/h |
| 7 | 2 x Basatú | 574 exp/min, 7,7 s, 21%, 0,0 quedas/h | 673 exp/min, 6,6 s, 15%, 0,0 quedas/h | 712 exp/min, 6,2 s, 13%, 0,0 quedas/h | 780 exp/min, 5,8 s, 10%, 0,0 quedas/h |
| 8 | 1 x Espinhaço | 421 exp/min, 0,7 s, 1%, 0,0 quedas/h | 441 exp/min, 0,5 s, 1%, 0,0 quedas/h | 448 exp/min, 0,5 s, 0%, 0,0 quedas/h | 453 exp/min, 0,5 s, 0%, 0,0 quedas/h |
| 8 | 1 x Basatú | 581 exp/min, 2,5 s, 6%, 0,0 quedas/h | 669 exp/min, 2,1 s, 4%, 0,0 quedas/h | 684 exp/min, 2,0 s, 4%, 0,0 quedas/h | 725 exp/min, 1,8 s, 3%, 0,0 quedas/h |
| 8 | 2 x Basatú | 622 exp/min, 7,2 s, 18%, 0,0 quedas/h | 736 exp/min, 6,1 s, 12%, 0,0 quedas/h | 759 exp/min, 6,0 s, 11%, 0,0 quedas/h | 906 exp/min, 4,3 s, 9%, 0,0 quedas/h |

## Números descartados

1. **Preço proporcional à peça** (10% a 40%). Saía mais barato refinar a espada de ferro e passar o grau do que refinar a de aço. O preço ficou igual para todas.
2. **Ganhos menores** (ataque +1 a +3, vida +3 a +12). O jogador que refinava só perdia tempo e dinheiro.
3. **Moedas mais altas** (30 a 320). Disputavam com a compra de peças; o mineral já é o custo principal.

## Progresso gravado

- O formato continua na versão 2. Cada peça é gravada com o nome comum e o grau vai num campo à parte.
- **Progresso antigo:** abre normalmente, com todas as peças no grau 0.
- **Progresso novo numa versão anterior do jogo:** as peças continuam lá, mas a versão antiga regrava sem os graus.

## Relação com a referência

Da biblioteca consultada veio só a ideia geral de melhorar equipamento com minério e chance de falha. Graus, custos, chances, ganhos, textos e a passagem de grau são próprios, e nenhum arquivo dela entrou no projeto.

## Fora desta etapa

Som da forja, brilho na arma do personagem e garantia depois de várias falhas seguidas.
