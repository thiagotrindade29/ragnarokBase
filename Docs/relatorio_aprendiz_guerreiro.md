# Do Aprendiz ao Guerreiro

23 de dezembro de 2026, ramo `biblia-visual`.

![Troca de classe, Talho Firme, Afronta, Fibra de Aço com um monstro atordoado, Curativo e Corpo Mole](classes/momentos.png)

## Como funciona agora

1. Todo personagem novo começa como **Aprendiz**. Cada monstro derrotado dá a mesma experiência para o nível do personagem e para o **nível de classe**, a barra roxa no canto da tela.
2. Cada nível de classe dá um ponto de habilidade. O Aprendiz vai até o 10 e ganha 9 pontos, o bastante para aprender tudo o que é dele.
3. No nível de classe 10 e com todos os pontos de habilidade gastos, o **Instrutor Ulric**, ao lado da fonte da praça, oferece a troca. Antes disso ele só conversa e diz o que falta.
4. Ao aceitar, o personagem vira **Guerreiro**, o nível de classe volta a 1 e a árvore nova se abre. Nível, atributos, equipamento, moedas e habilidades de Aprendiz continuam.

O Aprendiz ganha até 5 pontos de atributo pelo nível de classe (Precisão, Agilidade, Vigor, Força e Sorte). Eles pertencem à classe e não passam para o Guerreiro.

### Quem já jogava

O progresso antigo continua como Guerreiro, com o nível de classe igual ao nível do personagem, os mesmos pontos e tudo de Aprendiz já aprendido. O arquivo antigo fica guardado ao lado, com o final `.v2`.

## As habilidades

Nomes, textos e números são do Ardelume; a função de cada uma vem do pedido.

| Pedido | No jogo | O que faz |
|---|---|---|
| Habilidades Básicas | Noções de Viagem, 5 graus | Libera sentar (X). Sentado, vida e energia voltam de 1,5 a 2,5 vezes mais rápido |
| Primeiros Socorros | Curativo de Campo, 3 graus | Cura 10, 14 ou 18 por 5 de energia |
| Fingir de Morto | Corpo Mole | 12 s caído: os monstros em volta desistem, menos os que têm faro de detector |
| Perícia com Espada | Mão de Espadachim, 5 graus | Ataque +2 a +10, só com espada |
| Aumentar Recuperação de HP | Fôlego de Veterano, 5 graus | Parado, um pulso de vida a cada 8 s, até na luta, com número e brilho verdes |
| Recuperar HP em Movimento | Passo de Marcha | O pulso também vale andando, a 75%. É o presente da **Iara** por 6 lascas de casco e 8 folhas de Brotolho |
| Golpe Fulminante | Talho Firme, 10 graus | 140% a 250% de dano. Do grau 6 em diante, mira melhor e pode atordoar |
| Provocar | Afronta, 5 graus | A 7 tiles: defesa do alvo -12% a -45%, ataque dele +4% a +20%, por 18 s. Chefe só é atraído |
| Vigor | Fibra de Aço, 5 graus | Magia -10% a -40% e passo que não trava ao apanhar, de 10 a 18 s ou até 7 golpes |

Giro de Ferro, Guarda Cerrada e Brado de Desafio continuam.

### Janela de habilidades (K) e barra

![Janela do Guerreiro e a barra de oito atalhos](classes/janela_guerreiro.png)

- **Rascunho:** `+` e `-` escolhem os graus sem gastar nada; **Aplicar** confirma tudo de uma vez e **Desfazer** limpa. Fechar a janela sem aplicar desiste do rascunho. Não dá para tirar um grau de que outra escolha depende.
- **Barra de 8 atalhos:** arraste o ícone de uma habilidade ativa já aprendida até um atalho. Entre atalhos, elas trocam de lugar; solta no mundo, sai da barra. A arrumação fica gravada.
- Uma habilidade ativa nova entra sozinha no primeiro atalho livre. Em progressos antigos, cada uma começa na tecla que já tinha.

## O que mudou em relação ao pedido

| No pedido | No jogo | Motivo |
|---|---|---|
| Golpe até 400%, perícia até +40 | Até 250% e +10 | O nível máximo de hoje dá uns 45 de ataque; com os números cheios os monstros atuais cairiam em um golpe |
| Kit em 10 graus | Talho em 10, os outros em até 5 | O Guerreiro ganha 19 pontos: assim há escolha, sem graus vazios |
| Janela de troca e grupo | Não feitos | Precisam de outros jogadores; entram com o multiplayer |
| Caveira ou escudo partido | Escudo partido | Um símbolo só, legível em tamanho pequeno |

## Peso nos golpes

- O corpo avança 0,25 tile e volta em 0,15 s. A posição verdadeira não muda.
- Quem apanha pisca branco, e os dois congelam por 0,04 s (0,07 s no crítico).
- Apanhar andando atrasa o passo por um instante; a Fibra de Aço evita isso.
- Há quatro efeitos reaproveitáveis de 4 quadros: arco de corte, onda no chão, brilho que sobe e estrelas de atordoado. A cor vem de cada habilidade, então servem para as próximas classes.
- O Talho treme a tela em 2 pixels.

## A simulação

São 10 carreiras por coluna, do nível 1 ao 10, com as regras reais do jogo. O tempo é só de caça simulada; jogando de verdade demora mais. A curva de experiência do personagem não mudou.

| Chegada ao nível | Começando como Guerreiro (antes) | Começando como Aprendiz | Classe nessa hora |
|---|---|---|---|
| 3 | 1 min 39 s | 3 min 10 s | Aprendiz 5 |
| 5 | 6 min 39 s | 10 min 58 s | troca de classe |
| 7 | 12 min 17 s | 16 min 58 s | Guerreiro 6 |
| 10 | 22 min 38 s | 27 min 30 s | Guerreiro 10 |

- A troca aconteceu sempre no nível 5, entre 10 min 31 s e 12 min 00 s. Não houve nenhuma morte.
- O caminho até o nível 10 ficou cerca de 5 minutos (21%) mais longo, quase tudo na fase de Aprendiz.

**Ramalto**, com equipamento de loja, 10 poções grandes, desviando de 60% das magias e usando habilidades:

| Nível | Habilidades de antes | Com Mão de Espadachim |
|---|---|---|
| 8 | 77% | 88% |
| 9 | 96% | 94% |

A conferência que limita a magia mais forte do chefe foi de 70% para 72% da vida de alguém no nível 8. O chefe não mudou; o personagem de amostra é que compra peças em outra ordem agora.

## O que foi testado

- **Regras e simulações:** 154 testes, 15 deles novos. Na rodada completa, 147 de 153 passaram. Cinco das seis falhas eram expectativas antigas, como a classe inicial e a versão do arquivo; a sexta era o limite do Ramalto explicado acima. Corrigidas, essas seis e o teste acrescentado depois passaram.
- **Na cena, dentro do Unity:** 69 testes de cidade, campos, habilidades, monstros, chefe, progresso e classes. Sete falharam na primeira vez por supor um personagem novo já Guerreiro, ou a fala antiga do Ulric. Corrigidos, passaram.
- **No jogo gerado (`Ardelume.exe`):** abri uma cópia de um progresso real de nível 9. Nível, experiência, moedas, equipamento e atributos ficaram iguais, e a cópia `.v2` é idêntica ao arquivo antigo. Um personagem novo abre como Aprendiz. O registro repete a linha de erro do driver de vídeo (GpuFence), já conhecida.
- **Uma queda do Unity** no meio dos testes, junto com erros de processador registrados pelo Windows. Repetidos, os testes passaram.
- **Segunda leva (rascunho, pontos gastos e barra):** passaram os 108 testes de regras, 2 deles novos; os 29 de classes, habilidades e progresso dentro do Unity; e a simulação de ritmo, que deu os mesmos tempos. No meio do caminho, a janela "Project" do próprio Unity quebrou e derrubou 11 testes; reaberta, eles voltaram a rodar. Dois testes antigos usavam teclas fixas e foram adaptados. No `Ardelume.exe`, a mesma cópia de nível 9 abriu igual, com cada habilidade na tecla de sempre. Os testes de cidade, campos e chefes não foram repetidos nesta leva.
- **Terceira leva (desenho do Aprendiz):** dentro do Unity passaram as 35 conferências do projeto e os 29 testes de classes, habilidades e progresso. No `Ardelume.exe`, um personagem novo abriu com o desenho novo, e a cópia de nível 9 abriu como Guerreiro, com tudo no lugar. O Unity caiu uma vez no meio, com nove erros de processador no mesmo minuto; repetidos, os testes passaram. Cidade, campos e chefes não foram repetidos.
- **Quarta leva (Guerreiro sentado):** passaram as 35 conferências do projeto, os 6 testes de classes (1 novo: sentar com escudo, tirar o escudo sentado e levantar) e o das 8 direções do Guerreiro.
- **Não testado:** a troca de classe jogada do começo ao fim por uma pessoa, e a sensação dos golpes.

## O Aprendiz desenhado

O desenho parado foi aprovado em 2026-12-23 e já está no jogo, animado nas 8 direções, com e sem escudo.

![Andar, atacar, sentar e cair; embaixo, com escudo](classes/aprendiz_animado.png)

- Todo personagem novo aparece com mochila, lenço e colete. Ao virar Guerreiro com o Ulric, a aparência muda na hora.
- Parado, andar, atacar, habilidade, levar golpe, cair e sentar têm a mesma medida e o mesmo tempo do Guerreiro. O golpe acerta no mesmo instante de antes.
- Acertos sobre o que o gerador entregou: olhos do mesmo azul do Guerreiro, verde vivo do colete corrigido, uma mecha solta no andar de costas e o rastro ciano da espada, agora branco.
- Foram 32 gerações do PixelLab para as animações. Os originais estão em `Tools/PixelForge/pixellab/aprendiz`.

![Sentado nos Campos do Sul](classes/aprendiz_sentado.png)

## O Guerreiro sentado

Pedido e feito em 2026-12-23, com 8 gerações do PixelLab: o Guerreiro senta com desenho próprio nas 8 direções. Com escudo, ele o apoia no chão. Os outros desenhos dele não mudaram.

![Sentar sem escudo e com escudo](classes/guerreiro_sentar.png)

## O que ainda é provisório

- **Fingir** usa a queda nos dois, de propósito.
- O retrato e as janelas seguem o visual atual; a reforma da interface vem depois.
- A planilha enviada é privada e não abriu; usei a tabela colada na mensagem.

## Roteiro para testar

1. Para ver o começo, abra o jogo com um progresso novo (comando no fim). Seu progresso atual não é tocado.
2. Mate Brotolhos até o nível de classe 2 e aprenda Noções de Viagem (K). Aperte X para sentar e veja a vida subir.
3. Fale com o Ulric antes da hora: ele só conversa.
4. Com Corpo Mole, deixe um Espinhaço atacar e use a habilidade: ele deve ir embora.
5. No nível de classe 10, fale com o Ulric ainda com pontos sobrando: ele manda gastar. Gaste (K, `+`, Aplicar), volte e aceite. Confira que nada seu sumiu.
   Aproveite para arrastar as habilidades na barra, fechar o jogo e conferir se a ordem ficou.
6. Aprenda Talho e Afronta e repare no peso dos golpes: avanço, clarão, onda e tremor.
7. Leve 6 lascas de casco e 8 folhas de Brotolho para a Iara, na horta do moinho.
8. Abra também o seu progresso de sempre: deve continuar Guerreiro, com tudo no lugar.

Para abrir com um personagem novo, sem mexer no seu progresso:

```powershell
& "F:\Games_\meuRagnarok\ragnarokBase\Build\Windows\Ardelume.exe" -progresso "$env:USERPROFILE\Documents\Ardelume_teste\progresso.sav"
```
