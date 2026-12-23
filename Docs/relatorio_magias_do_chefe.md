# Magias do Ramalto

23 de dezembro de 2026, ramo `biblia-visual`.

![Os quatro momentos: aviso, pisada, esporos e fúria](chefe_magias/quatro_momentos.png)

## As três magias

| Magia | Quando | Aviso | O que faz | Como escapar |
|---|---|---|---|---|
| Pisada de Raízes | 35% de chance a cada 3 s de luta, recarga de 12 s | 1,5 s, círculo vermelho de 2,6 tiles em volta dele | 300% do ataque (cerca de 135 de dano no nível 9 com equipamento de loja) | Sair do círculo |
| Nuvem de Esporos | 35% de chance a cada 3 s, recarga de 14 s, até 6 tiles | 1,2 s, círculo roxo de 1,6 tile onde o jogador estava | Veneno: 4% da vida máxima a cada 2 s, por 8 s. Nunca derruba, para em 1 de vida | Sair do círculo |
| Fúria da Mata | Uma vez por luta, ao chegar a 50% da vida | 1 s, sem área | Golpes 20% mais rápidos até o fim da luta; o corpo fica avermelhado | Não há; é a hora de guardar poções |

- O nome da magia e uma barra de preparo aparecem sobre a cabeça dele. O círculo enche até a hora do efeito.
- Durante o preparo ele fica parado e não dá golpes comuns.
- Magia de área não erra, mas defesa, Guarda Cerrada e Brado de Desafio reduzem o dano.
- Se ele cair no meio do preparo, nada sai. Se o jogador fugir, ele volta, recupera a vida e a fúria acaba.

Tudo está em `Assets/Resources/Data/combat.json`, na lista `skills` do monstro. Qualquer outro monstro pode ganhar magias só com dados e um desenho em `Tools/PixelForge/skills.mjs`.

## O que mudou em relação ao texto recebido

| No texto | No jogo | Motivo |
|---|---|---|
| Pisada com 150% do ataque | 300%, e os golpes comuns do chefe caíram de 60 para 50 de ataque | Com 150%, desviar não compensava: na simulação, vencia 60% quem ficava parado e 61% quem desviava |
| Veneno de "pequena porcentagem" | 4% a cada 2 s, sem derrubar | Pressiona sem matar |
| Fúria ou chamado de dois Brotolhos | Fúria | Uma mudança de ritmo por vez; o chamado pode vir em outro chefe |
| Vitória perto de 96% no nível 9, com 60% de desvio | 89% só com golpes, 95% usando também as habilidades | Abaixo da meta para quem só bate; perto dela para quem joga com tudo |

## A simulação

200 lutas por caso, com 10 poções grandes. Quem desvia deixa de bater durante o aviso e mais meio segundo.

| Nível | Equipamento | Fica parado | Desvia 60% | Desvia sempre | Desvia 60% e usa habilidades |
|---|---|---|---|---|---|
| 7 | loja | 0% | 0% | 0% | 3% |
| 8 | loja | 9% | 44% | 86% | 81% |
| 9 | loja | 74% | 89% | 100% | 95% |
| 10 | loja | 88% | 95% | 100% | 97% |
| 7 | melhor possível | 94% | 96% | 100% | 97% |
| 8 a 10 | melhor possível | 100% | 100% | 100% | 100% |

Sem poção e desviando 60%, ninguém venceu em nenhum nível testado (7 a 10). A luta dura cerca de 1 minuto com equipamento de loja. Antes das magias, o nível 8 com equipamento de loja vencia 26%, e o nível 9, 96%.

## O texto sobre habilidades de classe

O jogo já funciona do jeito recomendado: dados em arquivo e um executor só.

| Recomendado | Situação |
|---|---|
| Habilidades em dados, com valores por grau | Já existe (`skills.json`, até 5 graus) |
| Custo de energia, recarga individual, pré-requisitos | Já existe |
| Dano = ataque x porcentagem - defesa | Já existe |
| Golpe forte, golpe em área, provocação | Já existem: Talho Firme, Giro de Ferro e Brado de Desafio |
| Tempo de conjuração e magia de área | Existe agora para monstros; falta ligar às classes, quando houver um mago |
| Efeitos com duração (veneno, pressa) | Existe agora |
| Atordoar, empurrar, prender no lugar | Não existe |
| Elementos e fraquezas | Não existe; só faz diferença com um segundo tipo de dano, junto com o mago |
| Aprendiz, Arqueiro, Mago, Acólito | Não existem; dependem dos personagens desenhados |

## O que foi testado

- Regras: 139 testes, todos passaram, 5 deles novos sobre magias.
- No mapa real, dentro do Unity: Ramalto 5 de 5, habilidades do Guerreiro 6 de 6, regras dos monstros 3 de 3. Um deles sai a pé do círculo e confere que não levou dano.
- `Ardelume.exe` gerado às 18:13: abriu na cidade com uma cópia do progresso, que ficou idêntica. O registro tem uma linha de erro do driver de vídeo (GpuFence), sem efeito visível. A luta com magias foi vista só no Unity.
- Os testes de jogo dos outros sistemas não rodaram de novo; ficam para antes de juntar na `main`.
- A diversão da luta e a dificuldade de desviar com a mão só o teste do jogador confirma.

## Roteiro para testar

1. Vá à clareira do Ramalto, no fundo do sul, com poções grandes, e ataque.
2. Quando aparecer o círculo vermelho, clique fora dele. Você não deve levar nada.
3. Fique de propósito em uma nuvem roxa e veja a etiqueta "Envenenado" e a vida roxa.
4. Leve o chefe até metade da vida e veja a fúria.
5. Fuja no meio da luta e volte: ele deve estar com a vida cheia e sem fúria.
