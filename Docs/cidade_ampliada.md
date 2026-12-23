# Solverde ampliada: relatório e roteiro de teste

**Situação em 2026-12-23:** construída no ramo `biblia-visual`, aguardando o seu teste. Nada foi para a `main` nem para o GitHub.

![Mapa da cidade](cidade_ampliada/mapa.png)

## O que mudou

| | Antes | Agora |
|---|---|---|
| Tamanho | 48 x 42 quadros | 96 x 84, quatro vezes a área |
| Moradores | 23 | 43 |
| Construções e objetos diferentes | 77 | 103 |
| Saídas | Sul | Sul aberta; norte e leste fechadas, com guarda |

A cidade antiga continua inteira no centro, como Praça Velha. Lojas, preços e falas são os mesmos; só o Guarda Bram mudou uma frase, porque as ruínas agora ficam a nordeste.

| Bairro | O que tem |
|---|---|
| Alto da Guilda (norte) | Porta norte, biblioteca, pátio de treino |
| Jardins da Capela (noroeste) | Capela, canteiros, arco de flores |
| Ruínas Antigas (nordeste) | Torre quebrada, arcos, estátua do viajante |
| Moinho (oeste) | Moinho de vento que gira, hortas, ponte sobre o rio |
| Mercado Grande (leste) | Praça de bancas, armazém, sobrado |
| Cais do Rio (sudoeste) | Tabuados sobre a água, barcos, casa do pescador |
| Porta do Sul | Muralha com torres, estábulo, saída para os Campos |
| Vila Baixa (sudeste) | Taverna da Lanterna, casas, poço, varais |

Também é novo o **rio**, com água em movimento. Não dá para atravessar a nado, só pela ponte.

Imagens tiradas do jogo rodando no Unity:

![Cais do Rio](cidade_ampliada/cais.png)

![Mercado Grande](cidade_ampliada/mercado.png)

![Moinho e ponte](cidade_ampliada/moinho.png)

## O que ainda é provisório

- **Os 20 moradores novos repetem os rostos atuais.** Cada um ganha o próprio quando o PixelLab estiver ativo.
- **As bancas do Mercado Grande são cenário.** Ninguém vende nada lá.
- **As portas não abrem.** O jogo ainda não tem interiores.
- **As estradas do norte e do leste não levam a lugar nenhum.** A do norte vai abrir para a Serra Clararrio.

## Correções no caminho

- A Dona Lume, que vende pães, ficava escondida atrás de uma árvore. Agora aparece.
- Árvores sorteadas não nascem mais na frente de portas e moradores.
- Quem cai em combate continua acordando na praça da fonte. Quem volta a pé do campo chega pela porta do sul.

## O que já foi testado

Testes rodados no Unity em 2026-12-23, em blocos separados:

- **Mapa e projeto:** 30 de 30.
- **Jogados na cidade e na viagem:** 17 de 17. Incluem conversar por clique com os 43 moradores, caminhadas longas sem entrar em parede, cair em combate e voltar, e passar do campo para a cidade.
- **Console:** nenhum erro.

| Ponto medido | Quadros por segundo no Unity, em 1920x1080 |
|---|---|
| Praça da fonte | 68 |
| Mercado Grande | 74 |
| Cais do Rio | 63 |
| Vila Baixa | 42 |
| Alto da Guilda | 67 |
| Ruínas Antigas | 65 |

A meta era pelo menos 30. O clique mais distante medido levou 7,8 ms para achar o caminho.

**Uma ocorrência:** na primeira tentativa o editor do Unity fechou sozinho no meio dos testes. O registro mostra falha no desenho da interface do próprio editor, sem nada do jogo na pilha, sete segundos depois de um erro de processador anotado pelo Windows. Isso sugere a máquina, mas não prova. Na repetição tudo passou.

O `Ardelume.exe` foi gerado e aberto com uma cópia do progresso do responsável: nível, ouro, equipamentos e graus de refino vieram iguais.

A suíte completa não foi rodada; fica para antes de juntar na `main`.

## Roteiro para você testar

1. Abra o jogo. O seu personagem deve aparecer na praça da fonte, com nível, itens e ouro iguais.
2. Vá ao Cais do Rio, a sudoeste, e ande pelos tabuados. Tente clicar na água.
3. Atravesse a ponte do Moinho e fale com o Peregrino Amon.
4. Passe pelo Mercado Grande e pela Vila Baixa. Veja se a tela engasga em algum ponto.
5. Suba até a porta do norte e às ruínas. Veja se fica preso em algum canto.
6. Compre algo do Dorn e da Dona Lume.
7. Saia pela porta do sul, lute, volte a pé. Depois caia em combate e volte à cidade.

O que mais ajuda saber: se o tamanho está bom, se algum bairro parece vazio ou confuso, e onde você se perdeu.
