# Habilidades do Guerreiro

Etapa 1 do [plano de sistemas](plano_sistemas.md), feita em 2026-12-22 no ramo `habilidades-guerreiro`. Os papéis vieram da [auditoria](mapeamento_habilidades.md); nomes, textos, ícones, efeitos e números são próprios.

![Talho Firme contra um Basatú](habilidades_talho.png)

## Como funciona no jogo

| Tecla | Habilidade | Uso | Efeito, do primeiro ao último grau | Energia | Recarga | Graus | Para aprender |
|---|---|---|---|---|---|---|---|
| 1 | **Talho Firme** | Golpe em um inimigo | Dano 140% a 180% | 10 a 14 | 7 s | 5 | Nível 2 |
| 2 | **Giro de Ferro** | Golpe em todos a até 1,9 quadro | Dano 100% a 140% | 12 a 16 | 9 s | 5 | Nível 4 e Talho Firme no grau 2 |
| 3 | **Guarda Cerrada** | Postura, exige escudo | Recebe de 35% a 55% menos dano por 6 a 8 s | 9 a 13 | 18 s | 5 | Nível 3 |
| 4 | **Brado de Desafio** | Inimigos a até 4,5 quadros | Eles vêm e causam de 20% a 34% menos dano por 8 a 10 s | 10 a 12 | 18 s | 3 | Nível 6 e Guarda Cerrada no grau 1 |
| — | **Fôlego de Veterano** | Sempre ativa | Vida +0,4 a +2,0% por segundo em descanso; energia +0,15 a +0,75 por segundo | — | — | 5 | Nível 5 |

- **Energia:** começa em 40, ganha 2 por nível e volta 1,2 por segundo, também durante a luta. Não depende de atributo.
- **Pontos de habilidade:** um por nível, a partir do nível 2. No nível 20 são 19 pontos para 23 graus, então não dá para ter tudo.
- **K** abre a janela para aprender. As teclas **1 a 4**, ou um clique na barra, usam a habilidade.
- Usar uma habilidade ocupa a vez de um golpe comum. O Talho anda até o alvo se ele estiver longe.
- Habilidades de golpe podem errar, como o ataque comum. O multiplicador vale antes do desconto da defesa.
- Quando não dá para usar, um aviso diz o motivo: sem energia, recarregando, sem escudo, sem alvo ou ainda não aprendida.
- Tirar o escudo encerra a Guarda na hora.

![Janela de habilidades](habilidades_janela.png)

| Giro de Ferro | Guarda Cerrada | Brado de Desafio |
|---|---|---|
| ![Giro](habilidades_giro.png) | ![Guarda](habilidades_guarda.png) | ![Brado](habilidades_brado.png) |

## Simulação antes dos números

As mesmas carreiras simuladas do [relatório de balanceamento](relatorio_balanceamento.md), com atributos distribuídos por igual. Cada linha é a média de 10 a 16 carreiras. Os estilos mudam só a ordem de aprendizado.

| Estilo | Do 1 ao 5 | Nível 5 | Nível 6 | Nível 7 | Nível 8 | Do 5 ao 9 | Diferença | Derrotas | Moedas do 5 ao 8 |
|---|---|---|---|---|---|---|---|---|---|
| Sem habilidades | 8 min 50 s | 3 min 34 s | 3 min 33 s | 3 min 52 s | 4 min 19 s | 15 min 19 s | 0% | 0,00 | 1317 |
| Equilibrado | 8 min 12 s | 3 min 49 s | 3 min 06 s | 3 min 36 s | 3 min 46 s | 14 min 19 s | -7% | 0,00 | 1263 |
| Ataque | 8 min 07 s | 3 min 08 s | 2 min 56 s | 3 min 33 s | 3 min 45 s | 13 min 23 s | -13% | 0,10 | 1104 |
| Defesa | 8 min 15 s | 3 min 41 s | 3 min 25 s | 3 min 38 s | 3 min 42 s | 14 min 28 s | -6% | 0,00 | 1222 |
| Só Talho | 8 min 22 s | 3 min 25 s | 3 min 05 s | 3 min 39 s | 3 min 25 s | 13 min 36 s | -11% | 0,10 | 1145 |

- **O caminho do nível 5 ao 9 fica de 6% a 13% mais curto.** O limite que defini para a etapa era 15%.
- A curva de experiência e os monstros **não mudaram**.
- A primeira versão dos números foi descartada. O Talho sozinho rendia mais que qualquer combinação (13% mais rápido), e a Guarda protegia pouco: o estilo Defesa perdia quase a mesma vida que o personagem sem habilidades.
- As diferenças de poucos segundos entre um nível e outro são variação do sorteio, não efeito das habilidades.

### Uma hora de caça em cada situação

Mesmo equipamento em todas as colunas. Cada célula mostra experiência por minuto, duração da luta, vida perdida por luta e derrotas por hora, sem usar poções. O jogador simulado insiste mesmo quando a luta é ruim.

| Nível | Situação | Sem habilidades: exp/min, luta, vida perdida, quedas/h | Equilibrado | Ataque | Defesa |
|---|---|---|---|---|---|
| 5 | 1 x Espinhaço | 226, 2,4 s, 8%, 0,0 | 256, 1,8 s, 7%, 0,0 | 244, 1,9 s, 7%, 0,0 | 234, 2,4 s, 8%, 0,0 |
| 5 | 2 x Espinhaço | 238, 5,8 s, 24%, 0,0 | 272, 5,7 s, 20%, 0,0 | 263, 4,5 s, 23%, 0,0 | 260, 6,3 s, 20%, 0,0 |
| 5 | 1 x Basatú | 214, 7,3 s, 37%, 2,0 | 274, 7,3 s, 26%, 0,0 | 247, 6,5 s, 32%, 0,0 | 263, 8,2 s, 26%, 0,0 |
| 5 | 2 x Basatú | 91, 11,4 s, 86%, 32,5 | 125, 12,8 s, 76%, 29,2 | 104, 9,9 s, 80%, 32,6 | 130, 14,2 s, 77%, 28,0 |
| 6 | 1 x Espinhaço | 257, 1,8 s, 6%, 0,0 | 273, 1,7 s, 6%, 0,0 | 276, 1,5 s, 5%, 0,0 | 264, 1,8 s, 6%, 0,0 |
| 6 | 2 x Espinhaço | 297, 4,5 s, 17%, 0,0 | 332, 4,3 s, 14%, 0,0 | 325, 3,5 s, 16%, 0,0 | 294, 5,4 s, 16%, 0,0 |
| 6 | 1 x Basatú | 273, 6,0 s, 27%, 0,0 | 319, 6,0 s, 21%, 0,0 | 297, 5,3 s, 24%, 0,0 | 293, 7,3 s, 22%, 0,0 |
| 6 | 2 x Basatú | 143, 10,9 s, 71%, 27,3 | 261, 11,4 s, 57%, 12,9 | 200, 9,5 s, 62%, 20,9 | 255, 14,2 s, 59%, 9,0 |
| 7 | 1 x Espinhaço | 289, 1,5 s, 5%, 0,0 | 323, 1,2 s, 4%, 0,0 | 316, 1,2 s, 4%, 0,0 | 302, 1,5 s, 4%, 0,0 |
| 7 | 2 x Espinhaço | 347, 3,6 s, 13%, 0,0 | 354, 4,2 s, 11%, 0,0 | 388, 2,7 s, 11%, 0,0 | 350, 4,6 s, 12%, 0,0 |
| 7 | 1 x Basatú | 358, 4,1 s, 19%, 0,0 | 389, 4,6 s, 15%, 0,0 | 416, 3,3 s, 14%, 0,0 | 388, 4,9 s, 16%, 0,0 |
| 7 | 2 x Basatú | 263, 8,9 s, 56%, 14,0 | 388, 9,7 s, 42%, 3,0 | 388, 7,2 s, 44%, 3,0 | 412, 10,8 s, 39%, 1,0 |
| 8 | 1 x Espinhaço | 332, 1,2 s, 3%, 0,0 | 348, 1,0 s, 3%, 0,0 | 350, 1,0 s, 3%, 0,0 | 342, 1,2 s, 3%, 0,0 |
| 8 | 2 x Espinhaço | 397, 3,2 s, 9%, 0,0 | 452, 2,5 s, 8%, 0,0 | 449, 2,5 s, 7%, 0,0 | 420, 3,2 s, 9%, 0,0 |
| 8 | 1 x Basatú | 403, 3,9 s, 14%, 0,0 | 436, 4,3 s, 11%, 0,0 | 465, 3,1 s, 11%, 0,0 | 431, 4,6 s, 11%, 0,0 |
| 8 | 2 x Basatú | 377, 8,5 s, 43%, 3,0 | 462, 9,2 s, 32%, 0,0 | 481, 6,5 s, 33%, 1,0 | 483, 10,1 s, 28%, 0,0 |

O ganho maior é onde o jogo era mais duro: **dois Basatús no nível 7** caem de 14 derrotas por hora para 1 a 3, e a vida perdida vai de 56% para 39% a 44%. No nível 5 essa luta continua sendo má ideia.

Para refazer as tabelas, rode o teste explícito `BalanceTests.HabilidadesNosNiveis5A8`. Os limites são conferidos em toda execução por `HabilidadesNaoEncurtamDemaisOsNiveis5A8`.

## Progresso gravado

- O arquivo ganhou dois campos opcionais: energia e graus aprendidos. **A versão do arquivo continua 2**, porque nada do que existia mudou de sentido.
- Quem já tinha um personagem recebe os pontos dos níveis que já subiu e começa com a energia cheia.
- **Voltar para uma versão antiga do jogo:** ela abre o arquivo, mas, ao gravar, descarta as habilidades. Os pontos voltam inteiros na versão nova. Nível, itens e moedas não são afetados.
- Ao abrir, o aprendizado é refeito grau por grau pelas regras atuais. O que não for mais possível volta como ponto livre.

## Onde fica cada coisa

| Arquivo | Conteúdo |
|---|---|
| `Assets/Resources/Data/skills.json` | Todos os números, textos e exigências |
| `Assets/Resources/Data/classes.json` | Habilidades da classe, energia e pontos por nível |
| `Assets/Scripts/Rules/Skills.cs` | Aprendizado e efeitos, sem Unity |
| `Assets/Scripts/Rules/Combat.cs` | Energia, recarga e dano |
| `Assets/Scripts/Combat/SkillEffects.cs` | Efeitos visuais |
| `Tools/PixelForge/skills.mjs` | Desenho dos ícones e efeitos |

Para mudar um desenho: `node Tools/PixelForge/skills.mjs` e depois **Solverde > Atualizar arte das habilidades**. As cenas não precisam ser remontadas.

## Limites conhecidos

- A recarga zera ao trocar de mapa; a energia não.
- O Brado só mostra valor completo em grupo. Sozinho, serve para juntar inimigos e enfraquecê-los.
- O Intelecto continua reservado: a energia do Guerreiro não depende dele.
- A escolha de habilidades é definitiva, como a dos atributos.
- Os níveis 9 a 20 não foram simulados com habilidades: ainda não há campos para eles.
