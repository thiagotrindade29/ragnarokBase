# Campos do Sul ampliados e regras dos monstros

![Mapa inteiro](campos_v2/mapa.png)

## O mapa

| | Antes | Agora |
|---|---|---|
| Tamanho | 48 x 44 | 100 x 92 |
| Chão por onde se anda | 1.692 tiles | 4.593 tiles |
| Monstros | 24 | 36 |
| Monstros a cada 1.000 tiles livres | 14 | 8 |

São 12 clareiras ligadas por trilhas no meio de mata fechada, com um lago, um rio e duas pontes. O perigo cresce para o sul. O traçado é próprio: da imagem de exemplo veio só a ideia de corredores sinuosos.

| Lugar | Onde | Quem vive lá |
|---|---|---|
| Campina | logo depois da entrada | 5 Brotolhos |
| Roça do moinho | noroeste | 5 Brotolhos |
| Bosque de outono | nordeste | 4 Brotolhos |
| Trilha velha | oeste | 3 Musgorras |
| Lago | centro | 4 Musgorras |
| Recanto da árvore antiga | leste, sem saída | 2 Musgorras |
| Pedreira | sudoeste | 3 Basatús, um por território |
| Pinheiral | canto sudoeste | 1 Basatú |
| Ruínas | sudeste | 5 Espinhaços |
| Toca | extremo sudeste | 3 Espinhaços |
| Clareira do chefe | fundo do sul, pela pedreira ou pela ponte | Ramalto |

## As regras, adaptadas

| Regra pedida | Como ficou |
|---|---|
| Comportamentos que se combinam | `[System.Flags]`: agressivo, bando, saqueador e detector. Ficam em `combat.json`, junto dos outros números de cada monstro, em vez de no Inspector de cada prefab |
| Cinco estados | Parado, passeio, perseguição, ataque e morto. Mantive um sexto, a volta para casa, senão daria para arrastar um monstro até a entrada |
| Procura a cada 0,5 s | Igual |
| Parado de 2 a 6 s | Igual |
| Desiste após 5 s sem alcançar | Igual. Uma volta grande demais por causa do rio também conta. A distância máxima varia por monstro |
| `NavMesh` e `OverlapSphere` | Usei a grade de caminhos e a lista de monstros que o jogo já tem. O `NavMesh` da Unity é feito para cenas 3D |
| Troca de alvo por muito mais dano | Precisa causar mais que 1,5 vez o dano do alvo atual, e uma folga de 15% da vida do monstro. O brado do Guerreiro provoca. Só vai aparecer de verdade com mais jogadores |
| Chamado de bando | Só vizinhos sossegados atendem, e quem atende não chama outros. Alcance de 6 tiles, não 10, que cobriria as ruínas inteiras |
| Renascimento individual | O controlador da área cuida disso. Comuns: de 9 a 22 s, como antes, e não 5 s, para as áreas não encherem de novo. Chefe: 30 min |
| 1 s de proteção ao nascer | Igual: surge aos poucos, não ataca nem é atacado |
| Corpo some em 2 s | Igual (1,9 s) |

Quem tem cada comportamento:

- **Brotolho:** saqueador. Recolhe itens esquecidos há mais de 4 s, até 5, e devolve tudo ao cair.
- **Musgorra:** passiva.
- **Espinhaço:** agressivo e de bando.
- **Basatú:** agressivo, sozinho no território.
- **Ramalto:** detector. Nada no jogo deixa alguém invisível ainda, então a regra existe e foi testada, mas não aparece.

## O chefe

> Depois deste relatório o Ramalto ganhou magias e os golpes comuns ficaram mais leves. Os números de vitória abaixo são da versão sem magias; os atuais estão em [magias do chefe](relatorio_magias_do_chefe.md).

O Ramalto agora é único e volta 30 minutos depois de cair, mesmo se o jogador sair e entrar no mapa. Fechar o jogo zera essa conta. Continua manso até ser atacado.

| | Antes | Chefe |
|---|---|---|
| Vida | 240 | 2.800 |
| Ataque | 38 | 60 |
| Defesa | 9 | 11 |
| Experiência | 125 | 900 |
| Itens | 60% de um broto | 2 ou 3 brotos e 80% de uma poção grande |

Nenhum item raro cai dele: isso espera as missões. A arte é a mesma já aprovada, sem aumentar de tamanho.

Vitórias em 200 lutas simuladas, sem usar habilidades:

| Nível | Equipamento | Sem poção | 10 poções rosas | 10 poções grandes | Duração | Poções grandes usadas |
|---|---|---|---|---|---|---|
| 7 | comprado | 0% | 0% | 0% | 55 s | 10,0 |
| 7 | melhor | 0% | 4% | 100% | 42 s | 6,6 |
| 8 | comprado | 0% | 0% | 26% | 59 s | 10,0 |
| 8 | melhor | 0% | 57% | 100% | 40 s | 5,1 |
| 9 | comprado | 0% | 0% | 96% | 58 s | 9,5 |
| 9 | melhor | 0% | 84% | 100% | 37 s | 4,6 |
| 10 | comprado | 0% | 0% | 100% | 55 s | 8,8 |
| 10 | melhor | 0% | 94% | 100% | 36 s | 4,3 |

A primeira versão, com 1.500 de vida, caía até para o nível 7 e foi reforçada.

## O ritmo de subir de nível

A curva de experiência não mudou. Do nível 7 ao 9 a simulação dá 3 min 51 s, 4 min 04 s e 4 min 07 s; antes do mapa novo eram 3 min 51 s, 4 min 13 s e 4 min 00 s. A simulação usa um tempo fixo de caminhada, então explorar o mapa novo vai levar mais tempo que isso. O atalho de caçar só Ramalto deixou de existir.

## O que foi testado

- **Regras e projeto:** 96 testes, todos passaram.
- **Simulações de equilíbrio:** 9. Uma falhou, a do chefe fraco demais; passou depois do reforço.
- **Jogados no mapa novo:** 46. Um falhou por erro do próprio teste do saqueador; corrigido, passou.
- **Console:** nenhum erro.

A suíte completa fica para antes de juntar na `main`.

**`Ardelume.exe`:** gerado e aberto na cidade com uma cópia do progresso do responsável; nível, ouro e refino vieram iguais. O mapa novo eu vi rodando no Unity, a 77 quadros por segundo com os 36 monstros, não no executável.

## Roteiro para testar

1. Leia a Yara na entrada e siga as trilhas. Diga se dá para se localizar.
2. Deixe um item no chão perto de um Brotolho por uns 5 segundos. Depois derrube o ladrão.
3. Bata em um Espinhaço com outro por perto. O vizinho deve vir junto, com um "!" na cabeça.
4. Derrube um monstro e espere: o novo surge aos poucos.
5. Vá à clareira do Ramalto. Com espada de ferro, leve muitas poções grandes; sem elas, a queda é certa.
