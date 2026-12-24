# Arqueiro

23 de dezembro de 2026, ramo `biblia-visual`. Primeiro dos três módulos da expansão. Os outros dois (Minas de Solverde; runas, missões e revisão do refino) ainda não começaram.

![Acerto, Disparo Duplo, mira da Saraivada, chuva de flechas, bancada e falta de flechas](arqueiro/momentos.png)

## Como funciona

1. Aprendiz no nível de classe 10, sem pontos de habilidade sobrando, fala com a **Caçadora Lira**, ao lado da Porta do Sul.
2. Ela entrega um **Arco curto** e **200 Flechas comuns** e devolve os pontos de atributo para distribuir. Espada e escudo vão para a mochila. Se não couber tudo, nada muda e ela avisa.
3. O arco atira a **5 tiles** e chega a 8 com Olhos de Águia. O personagem anda sozinho até ter alcance e linha de tiro livre.
4. A flecha passa sobre água, cerca, banco e pedra baixa. Muro, casa, tronco e pedra alta bloqueiam.
5. Acerto e dano são decididos quando a flecha sai; o monstro só sente quando ela chega.
6. Com arco, **Precisão** aumenta o dano. Força não conta.

## Flechas

| Flecha | Ataque | Nível | Onde conseguir |
|---|---|---|---|
| Comum | +0 | 1 | Tarin vende por 1 moeda; Dorn faz 50 com 2 folhas e 10 moedas |
| de ferro | +8 | 5 | Dorn faz 50 com 1 basalto e 30 moedas |
| de espinho | +12 | 7 | Dorn faz 50 com 2 espinhos, 1 basalto e 50 moedas |

- O contador fica ao lado da vida e fica vermelho abaixo de 20. Sem flechas não há tiro nem habilidade de tiro.
- A flecha em uso aparece na janela do personagem (C). Clicar em outra troca.
- Ninguém compra flechas de volta, para fabricar não virar lucro.

## Habilidades

| Habilidade | Graus | O que faz |
|---|---|---|
| Disparo Duplo | 10 | Dois tiros por uma flecha, 105% a 150% cada |
| Saraivada | 5 | Área de 3 x 3 escolhida no chão, 120% a 180%, 3 flechas, empurra 1 tile. Chefe não é empurrado. Botão direito ou Esc desiste sem gastar |
| Foco do Caçador | 5 | Tiros 8% a 20% mais rápidos e mais certeiros, 20 a 40 s |
| Olhos de Águia | 5 | Alcance +1 a +3 e precisão +3 a +15, só com arco |
| Postura Firme | 5 | Precisão e Agilidade +1 a +5 |
| Entalhar Flechas | 1 | Favor da Lira (5 folhas e 3 lascas). 1 lasca vira 30 flechas em qualquer lugar |

Peças novas no Tarin: Arco de caça (820), Arco de teixo (1.700), Capuz de batedor (300) e Gibão de batedor (700).

## Equilíbrio (simulação, não jogo real)

Dano por segundo de 4% a menos a 4% a mais que o Guerreiro, dos níveis 5 ao 10, com vida e defesa menores. Do começo ao nível 10: 26 min pelo Arqueiro e 28 min pelo Guerreiro.

Contra o Ramalto, 200 lutas por linha, com 10 poções grandes e o equipamento que a carreira simulada tinha em cada nível:

| Nível | Parado | Recua metade das vezes | Recua metade e usa habilidades | Recua sempre |
|---|---|---|---|---|
| 7 | 2% | 25% | 63% | 100% |
| 8 | 12% | 71% | 90% | 100% |
| 9 | 37% | 92% | 92% | 100% |

Sem poção, nem recuando sempre se vence.

**Mudança no Ramalto:** na primeira simulação, quem só corria em volta vencia 85% das lutas já no nível 7. Agora ele acelera de 2,6 para 3,6 tiles por segundo quando o alvo está a mais de 2 tiles. O jogador corre a 3,9, então ainda dá para escapar. Para o Guerreiro colado nele, nada muda; fugir ficou mais difícil.

**Contra tiro seguro:** monstro que não alcança o atirador em 5 s desiste, recupera a vida e ignora golpes até chegar em casa.

## Diferente do texto pedido

- A flecha comum usa folhas, e não brotos: o broto só cai do Ramalto.
- Flecha de cristal, elementos e "revelar inimigos escondidos" ficam para as Minas, onde esses inimigos vão existir.
- A cidade já tinha nível de classe, troca de classe, barra de atalhos, refino e magias do chefe. Nada disso foi refeito.

## Desenho próprio

![O tiro nas oito direções](arqueiro/oito_direcoes.png)

Desenho parado aprovado em 23 de dezembro de 2026. Animações do Arqueiro feitas a partir dele: parado, andar, atirar, levar golpe, cair, mira das habilidades e sentar, nas oito direções. Na promoção com a Lira a roupa muda na hora.

- Os quadros vêm do PixelLab e ficam em `Tools/PixelForge/pixellab/arqueiro`. Nada foi redimensionado.
- O tiro e a queda a nordeste foram refeitos. De costas, o gerador trocava o arco de mão no meio do movimento; o tiro para o norte usa só os três quadros com o arco no lado certo e por isso tem menos movimento que os outros.
- Flechas soltas desenhadas pelo gerador foram apagadas: a flecha que voa é a do jogo.
- O desenho mostra sempre o mesmo arco e a mesma roupa, seja qual for a peça equipada, como já acontece com o Guerreiro.

![Aprendiz, Guerreiro e Arqueiro](arqueiro/prova_desenho.png)

**Ainda provisório:** a Lira usa o desenho de caçador que já existia.

## Roteiro de teste

1. Com um Aprendiz de classe 10, falar com a Lira e aceitar.
2. Distribuir os pontos (C) e aprender Disparo Duplo ao subir de classe (K).
3. Atirar em um monstro atrás de uma árvore e em um do outro lado do rio.
4. Usar a Saraivada, desistir com o botão direito e usar de novo.
5. Fabricar flechas no Dorn, aba Fabricar, e trocar a flecha na janela C.
6. Enfrentar o Ramalto recuando entre os tiros.

## Checagem feita

- Regras e simulações no editor: 118 testes de regras, 13 de equilíbrio e 35 do projeto passaram.
- Cena real, por cliques simulados: Arqueiro 7, classe 6, habilidades 6, regras dos monstros 3, Ramalto 6, Basatú 6, campo 12, progresso 18 e cidade 15 passaram. Na cidade, o teste de contagem falhou primeiro porque esperava 43 moradores; com a Lira são 44, o número foi corrigido e ele passou.
- O jogo gerado abriu com um Arqueiro de teste e com uma cópia de um progresso antigo de Guerreiro, sem erros.
- **Ninguém jogou esta versão ainda.** A sensação do tiro, da mira e do ritmo só o teste de uma pessoa confirma.
- Depois do desenho próprio: projeto 37, Arqueiro 8 (inclui tiro nas oito direções, sentar e a roupa na promoção), classe 6 e progresso 18 passaram, e o jogo gerado abriu com o Arqueiro novo, sem erros.
