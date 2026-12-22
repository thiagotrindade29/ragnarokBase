# Relatório de balanceamento

As tabelas saem dos testes em `Assets/Tests/EditMode` (`BalanceTests.cs` e `FieldBalanceTests.cs`), que usam as regras e os dados reais do jogo e falham se o ritmo sair dos limites. Para refazê-las, rode esses testes e abra `Temp/balanceamento_*.md`.

# Campos do Sul até o nível 8 (2026-12-22)

## Conclusões

- **O Basatú resolve o vazio depois do nível 6.** Ele vira a melhor caça nos níveis 6 a 9 e nenhum nível fica mais lento.
- **A curva de experiência não mudou.** Não foi preciso.
- **Correção de um número do pedido:** do nível 7 ao 8 faltam **1.111 XP**, não 247. O 247 é a diferença entre o custo do nível 8 (1.358) e o do 7 (1.111).
- **Os valores iniciais propostos não bastavam.** Com eles, o nível 7 quase não mudava (4 min 37 s para 4 min 35 s), a renda caía e o Basatú virava a melhor caça já no nível 3. Por isso ficou mais forte e mais valioso.
- **No nível 7, o Basatú e o Espinhaço rendem perto do mesmo no jogo real.** O Basatú paga em lutas mais longas e perigosas; o Espinhaço, em lutas rápidas. É uma escolha, não uma troca obrigatória.
- **Com o melhor equipamento, o campo continua fácil.** No nível 7, um Basatú tira 5% da vida, contra 1% do Espinhaço. Melhorou, mas dificuldade de verdade para quem está bem equipado pede uma região nova.

## Valores do Basatú

| | Proposta | Final | Motivo |
|---|---|---|---|
| Vida | 135 | 185 | A luta era curta demais para parecer resistente |
| Ataque | 20 | 28 | Com 20, uma luta no nível 7 tirava só 6% da vida |
| Defesa | 6 | 10 | Com 6, ele já era a melhor caça no nível 3 |
| Precisão | 11 | 18 | Acompanha a esquiva do Guerreiro, que cresce com o nível |
| Esquiva | 4 | 6 | Pesado, continua fácil de acertar |
| Experiência | 52 | 92 | Acompanha a vida e o risco maiores |
| Velocidade | 1,5 | 1,5 | — |
| Intervalo entre golpes | 1,8 s | 1,8 s | — |

- **Território:** ataca a menos de 2,6 quadros, desiste a 5,5 quadros de casa e volta para lá. Reaparece em 22 s.
- **Quatro pontos, um Basatú em cada:** pedreira, leste da pedreira, norte e sul das ruínas. Nenhum fica junto à saída do mapa.

| Item | Chance | Venda ao Dorn |
|---|---|---|
| Fragmento de basalto | 80% | 25 |
| Núcleo mineral | 8% | 110 |
| Poção rosa | 6% | — |

## Ritmo por nível, antes e depois

"Antes" é o mesmo campo sem o Basatú. São 30 carreiras simuladas.

| Nível | Exp para subir | Tempo antes | Tempo agora | Exp/min antes | Exp/min agora | Mortes antes / agora | Dinheiro/min antes | Dinheiro/min agora | O que se caça agora |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 60 | 0 min 25 s | 0 min 25 s | 140 | 140 | 0,00 / 0,00 | 0 | 0 | Musgorra 100% |
| 2 | 170 | 1 min 52 s | 1 min 52 s | 90 | 90 | 0,00 / 0,00 | 0 | 0 | Musgorra 100% |
| 3 | 312 | 3 min 08 s | 3 min 08 s | 99 | 99 | 0,03 / 0,03 | 63 | 63 | Musgorra 78%, Espinhaço 22% |
| 4 | 480 | 3 min 20 s | 3 min 20 s | 144 | 144 | 0,00 / 0,00 | 65 | 65 | Espinhaço 98%, Musgorra 2%, Basatú 0% |
| 5 | 671 | 4 min 06 s | 3 min 48 s | 163 | 176 | 0,00 / 0,00 | 76 | 69 | Espinhaço 95%, Basatú 5% |
| 6 | 882 | 4 min 37 s | 3 min 37 s | 191 | 244 | 0,00 / 0,00 | 97 | 77 | Basatú 94%, Espinhaço 6% |
| 7 | 1111 | 4 min 24 s | 3 min 51 s | 252 | 288 | 0,00 / 0,00 | 90 | 92 | Basatú 100% |
| 8 | 1358 | 4 min 53 s | 4 min 13 s | 277 | 321 | 0,00 / 0,00 | 134 | 95 | Basatú 100% |
| 9 | 1620 | 5 min 19 s | 4 min 01 s | 304 | 402 | 0,00 / 0,00 | 144 | 107 | Basatú 99%, Espinhaço 1% |

Até o nível 8: antes 21 min 56 s, agora 20 min 03 s.

A renda por minuto **cai** nos níveis 5, 6, 8 e 9: o Basatú troca dinheiro por experiência. Isso segura a inflação, mas atrasa as compras caras. O refino, proposto em [plano_sistemas.md](plano_sistemas.md), daria outro uso aos minerais.

## Níveis 5 a 8, lado a lado

Um contra um e sem poções, com as peças que o jogador simulado compra no caminho. Os 144 cenários, com um e dois inimigos, três equipamentos e com ou sem poções, estão em [balanceamento_cenarios.md](balanceamento_cenarios.md).

| Nível | Monstro | XP/min | Luta | Vida perdida por luta | Derrotas/h | Dinheiro/min | Itens/min |
|---|---|---|---|---|---|---|---|
| 5 | Musgorra | 196 | 3,6 s | 3% | 0,0 | 119 | 7,3 |
| 5 | Espinhaço | 226 | 2,4 s | 8% | 0,0 | 125 | 5,5 |
| 5 | Basatú | 214 | 7,3 s | 37% | 2,0 | 74 | 2,2 |
| 6 | Musgorra | 216 | 3,1 s | 2% | 0,0 | 144 | 8,1 |
| 6 | Espinhaço | 257 | 1,8 s | 6% | 0,0 | 146 | 6,2 |
| 6 | Basatú | 273 | 6,0 s | 27% | 0,0 | 91 | 2,9 |
| 7 | Musgorra | 251 | 2,2 s | 1% | 0,0 | 160 | 9,5 |
| 7 | Espinhaço | 289 | 1,5 s | 5% | 0,0 | 152 | 7,0 |
| 7 | Basatú | 358 | 4,1 s | 19% | 0,0 | 109 | 3,6 |
| 8 | Musgorra | 281 | 1,8 s | 1% | 0,0 | 172 | 10,3 |
| 8 | Espinhaço | 332 | 1,2 s | 3% | 0,0 | 178 | 8,0 |
| 8 | Basatú | 403 | 3,9 s | 14% | 0,0 | 133 | 4,4 |

- **Dois Basatús ao mesmo tempo são perigosos no nível 7:** tiram 56% da vida e derrubam o jogador 14 vezes por hora, se ele não usar poções. Os territórios são separados para isso não acontecer por acaso.
- **Só com o equipamento inicial**, um Basatú tira 52% da vida no nível 5 e 33% no nível 7.
- **Poções aceleram, mas custam caro:** no nível 7, a caça ao Basatú sobe de 358 para 663 XP por minuto e a renda cai de 109 para 82.

## Conferência na cena real

Jogador automático, só com cliques, 4 minutos de jogo por caça, nível 7, peças compradas.

| Rodada | Caça | Vitórias | XP/min | Dano recebido/min | Quedas |
|---|---|---|---|---|---|
| 1 (Basatú com 84 XP) | Basatú | 17 | 385 | 177 | 0 |
| 1 | Espinhaço | 38 | 403 | 136 | 0 |
| 2 (Basatú com 92 XP, valor final) | Basatú | 12 | 399 | 195 | 0 |
| 2 | Espinhaço | 38 | 370 | 130 | 0 |

São poucas rodadas, e outros monstros entram nas lutas; diferenças de 5% a 10% são acaso. Depois da primeira rodada, a experiência subiu de 84 para 92 e a caminhada suposta na simulação caiu de 4 para 3 segundos por luta, para se aproximar da cena.

**Limite desta medição:** a carreira inteira até o nível 8 foi só simulada. Na cena real, o nível 7 foi jogado por alguns minutos.

# Etapa anterior: Guerreiro (2026-12-22)

Medições feitas antes do Basatú, com 4 s de caminhada por luta.

## Conclusões

- **O Guerreiro chega ao nível 10 só com a espada de treino e o que ganha nos Campos do Sul**, em cerca de 33 minutos de caça simulada.
- **A curva de experiência não mudou.** Nenhum nível ficou travado, então não houve motivo para mexer nela.
- **O crescimento automático por nível diminuiu**, porque os 3 pontos por nível repõem a diferença. Quem gasta os pontos luta como antes; quem não gasta demora mais.
- **Nenhuma distribuição trava o jogador.** Entre a melhor e a pior há 5 minutos de diferença. Precisão é a mais fraca contra estes monstros, porque o acerto já parte de perto do limite.
- **A partir do nível 7, com o melhor equipamento, o campo fica fácil demais:** um Espinhaço tira cerca de 1% da vida. A etapa seguinte criou o Basatú por isso.

## Tempo por nível

| Nível | Tempo no nível | Derrotas de monstros | Exp do nível | Presa mais comum | Dinheiro das vendas | Mortes | Vida | Ataque | Defesa |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 min 27 s | 2,0 | 60 | Musgorra | 0 | 0,00 | 120 | 18 | 4 |
| 2 | 1 min 52 s | 6,0 | 170 | Musgorra | 0 | 0,00 | 133 | 21 | 4 |
| 3 | 3 min 10 s | 8,8 | 312 | Musgorra | 198 | 0,03 | 147 | 24 | 5 |
| 4 | 3 min 23 s | 13,2 | 480 | Espinhaço | 217 | 0,03 | 165 | 27 | 8 |
| 5 | 4 min 09 s | 17,8 | 671 | Espinhaço | 319 | 0,00 | 186 | 30 | 10 |
| 6 | 4 min 22 s | 23,4 | 882 | Espinhaço | 354 | 0,00 | 202 | 38 | 12 |
| 7 | 4 min 47 s | 28,9 | 1111 | Espinhaço | 469 | 0,00 | 220 | 43 | 13 |
| 8 | 5 min 02 s | 35,9 | 1358 | Espinhaço | 718 | 0,00 | 238 | 46 | 15 |
| 9 | 5 min 16 s | 43,0 | 1620 | Espinhaço | 725 | 0,00 | 262 | 49 | 17 |

Tempo total até o nível 10: 32 min 34 s (de 29 min 47 s a 34 min 39 s, 30 carreiras). Vitórias: 179. Equipamentos que caíram: 5,2.

Compras da carreira 1: Botas de trilha (nv 3), Colete de couro (nv 4), Espada de ferro (nv 5), Amuleto de folha (nv 6), Elmo de vigia (nv 7), Cota de malha (nv 8), Amuleto de presa (nv 9).

| Distribuição | Tempo até o nível 10 |
|---|---|
| Equilibrado | 32 min 34 s |
| Só Força | 32 min 26 s |
| Só Vigor | 32 min 06 s |
| Só Agilidade | 35 min 26 s |
| Só Precisão | 37 min 05 s |
| Só Sorte | 35 min 37 s |
| Sem gastar | 37 min 32 s |

### Como o jogador simulado se comporta

Ele distribui os pontos, escolhe a presa que mais rende sem risco e descansa até 70% da vida. Volta à cidade para vender e comprar a melhoria com melhor custo.
Suposições que não vêm dos dados: 4 s de caminhada por luta, 1,5 s para pegar itens, 75 s por ida à cidade e 40% de chance de um segundo Espinhaço entrar na luta.

### Conferência na cena real

Um jogador automático, só com cliques, caçou Brotolhos no campo verdadeiro com o equipamento inicial.

| Nível | Simulado | Na cena |
|---|---|---|
| 1 | 27 s | 27 s |
| 2 | 1 min 52 s | 1 min 26 s |

Ele não morreu. Na primeira tentativa, foi direto aos Espinhaços e **morreu**: eles atacam juntos, e a simulação só previa um contra um.
O modelo foi corrigido depois disso. Do nível 3 ao 10, o ritmo foi só simulado.

## Dificuldade dos monstros

| Nível | Equipamento | Brotolho: tempo / vida perdida / vitórias | Musgorra: tempo / vida perdida / vitórias | Espinhaço: tempo / vida perdida / vitórias | Vitórias contra dois Espinhaços |
|---|---|---|---|---|---|
| 1 | só espada de treino | 2,2 s / 8% / 100% | 7,7 s / 30% / 100% | 4,8 s / 43% / 100% | 7% |
| 3 | só espada de treino | 1,5 s / 4% / 100% | 5,0 s / 15% / 100% | 3,3 s / 23% / 100% | 95% |
| 3 | melhor do nível | 1,0 s / 1% / 100% | 3,4 s / 3% / 100% | 2,4 s / 8% / 100% | 100% |
| 5 | só espada de treino | 1,0 s / 2% / 100% | 3,6 s / 8% / 100% | 2,4 s / 14% / 100% | 100% |
| 5 | melhor do nível | 0,5 s / 0% / 100% | 1,8 s / 1% / 100% | 1,2 s / 2% / 100% | 100% |
| 7 | só espada de treino | 0,9 s / 1% / 100% | 2,7 s / 5% / 100% | 1,8 s / 10% / 100% | 100% |
| 7 | melhor do nível | 0,1 s / 0% / 100% | 1,3 s / 1% / 100% | 0,8 s / 1% / 100% | 100% |
| 10 | só espada de treino | 0,7 s / 0% / 100% | 1,9 s / 3% / 100% | 1,3 s / 6% / 100% | 100% |
| 10 | melhor do nível | 0,1 s / 0% / 100% | 0,9 s / 0% / 100% | 0,7 s / 1% / 100% | 100% |

Cada célula: duração da luta, parte da vida perdida e vitórias, sem usar poções. As ruínas são perigosas nos níveis 1 e 2, como se espera da área mais distante.

## Efeito dos atributos

| 10 pontos em (nível 5, espada de ferro) | Tempo contra Musgorra | Vida perdida para Espinhaço | Tempo contra Espinhaço |
|---|---|---|---|
| nada | 3,27 s | 17,8% | 2,11 s |
| Força | 2,29 s | 14,7% | 1,71 s |
| Agilidade | 2,92 s | 16,1% | 1,90 s |
| Vigor | 3,27 s | 9,4% | 2,11 s |
| Precisão | 3,27 s | 16,8% | 1,90 s |
| Sorte | 3,01 s | 17,0% | 2,01 s |

Musgorra não tem esquiva, então Precisão não muda nada contra ela.

## Comparação com a etapa anterior

| Nível | Etapa anterior (vida / ataque / defesa / precisão / esquiva) | Guerreiro equilibrado, sem peças | Musgorra antes / agora | Espinhaço antes / agora (vida perdida) |
|---|---|---|---|---|
| 1 | 120 / 18 / 4 / 12 / 8 | 120 / 18 / 4 / 12 / 8 | 7,8 s / 7,8 s | 46% / 46% |
| 3 | 148 / 24 / 6 / 14 / 10 | 146 / 24 / 5 / 16 / 11 | 5,0 s / 5,0 s | 21% / 22% |
| 5 | 176 / 30 / 8 / 16 / 12 | 172 / 30 / 6 / 20 / 14 | 3,5 s / 3,5 s | 12% / 14% |
| 7 | 204 / 36 / 10 / 18 / 14 | 198 / 36 / 7 / 24 / 17 | 2,7 s / 2,7 s | 8% / 9% |
| 10 | 246 / 45 / 13 / 21 / 17 | 232 / 45 / 8 / 29 / 21 | 2,0 s / 1,9 s | 3% / 5% |

| Por nível | Vida | Ataque | Defesa | Precisão | Esquiva | Pontos |
|---|---|---|---|---|---|---|
| Antes | 14 | 3 | 1 | 1 | 1 | 0 |
| Agora | 8 | 2 | 0 | 1 | 1 | 3 |

Um personagem salvo na etapa anterior abre um pouco mais fraco até gastar os pontos que recebeu. A tela mostra quantos há.

## Dinheiro e melhorias

As vendas rendem cerca de 65 moedas por minuto nos níveis 3 e 4, 80 nos níveis 5 e 6 e 140 nos níveis 8 e 9.

| Peça | Nível | Preço | Caça para pagar, no nível exigido |
|---|---|---|---|
| Botas de trilha | 2 | 170 | cerca de 3 min |
| Broquel de carvalho | 2 | 190 | cerca de 3 min |
| Espada de ferro | 2 | 260 | cerca de 4 min |
| Elmo de vigia | 3 | 320 | cerca de 5 min |
| Espada de aço | 5 | 780 | cerca de 10 min |
| Guarda-folha | 6 | 880 | cerca de 11 min |
| Lâmina Clararrio | 7 | 1650 | cerca de 17 min |
| Peitoral Alvorecer | 8 | 1900 | cerca de 14 min |

As duas últimas ficam como objetivo para depois do nível 10; na simulação ninguém as compra antes.

## Itens que caem

| Peça | Monstro | Chance | Em média |
|---|---|---|---|
| Broquel de carvalho | Musgorra | 3% | 1 a cada 33 vitórias |
| Botas de trilha | Espinhaço | 3% | 1 a cada 33 vitórias |

Os materiais e poções mantêm as chances da etapa anterior.

## Depois das habilidades

Os números acima são de um personagem sem habilidades. Com elas, o caminho do nível 5 ao 9 fica de 6% a 13% mais curto e a luta contra dois Basatús deixa de ser quase sempre fatal no nível 7. A comparação completa está em [habilidades_guerreiro.md](habilidades_guerreiro.md).
