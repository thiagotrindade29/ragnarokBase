# Minas de Solverde

23 de dezembro de 2026, ramo `biblia-visual`. Segundo dos três módulos da expansão. O terceiro (runas, quadro de missões e revisão do refino) ainda não começou.

![Acampamento, galeria, aviso do martelo, sobrecarga, baú e entrada](minas/momentos.jpg)

## O mapa

- 110 x 96 tiles, 4.848 tiles livres, 40 monstros e um chefe (8,5 por mil tiles).
- A entrada é uma boca de mina na pedreira dos Campos do Sul. Só passa quem tem **nível 10** ou já venceu o Ramalto.
- Do norte para o leste: acampamento seguro, túneis de cristal, galeria dos trilhos com pontes sobre fendas, salão de escavação e, depois da ponte de ferro, a arena do Kargath.
- É escuro. O personagem leva uma lanterna; cristais, braseiros e postes iluminam o resto.
- O **Mercador Breno**, no acampamento, vende poção grande, antídoto e flechas, e guarda um **baú de 36 espaços**.

## Os monstros

| Monstro | Vida | Ataque | Exp. | Elemento | Comportamento |
|---|---|---|---|---|---|
| Morcego de Cristal | 310 | 44 | 125 | Vento | Ataca e chama o bando |
| Rastejador de Fenda | 480 | 52 | 150 | Veneno | Ataca, recolhe itens; 30% de chance de envenenar |
| Golem de Quartzo | 820 | 68 | 235 | Terra | Só revida |
| Sentinela Sombria | 640 | 62 | 235 | Água | Fica escondida e embosca a 3 tiles. O Foco do Caçador a revela a 9 |
| **Kargath, o Colosso de Ferro** | 6.000 | 86 | 2.400 | Terra | Chefe, volta em 30 minutos |

## Elementos

Fogo contra Terra, Terra contra Vento e Vento contra Água causam 150%. Fogo contra Água e Vento contra Terra causam 50%. O nome do monstro sob o cursor mostra o elemento e a fraqueza. Só flechas têm elemento por enquanto: incendiária (Fogo), de vento (Vento) e de espinho (Terra).

## As magias do Kargath

1. **Martelo Sísmico:** corredor vermelho de 5 x 2 tiles, 1,4 s de aviso. Quem fica leva 240% e atordoa por 1,5 s. Dois passos para o lado bastam.
2. **Sobrecarga Magnética**, uma vez, na metade da vida: puxa 2 tiles e dá a ele 30% de couraça por 10 s. A **Afronta** do Guerreiro derruba a couraça.
3. **Chamado de Minério**, uma vez, com 25% da vida: traz dois Morcegos. Eles vão embora se você fugir.

## Itens e receitas do Dorn

- Peças de nível 12 que caem nas Minas: Espada larga (3%, Golem), Arco composto (4%, Sentinela), Cota de malha leve (3%, Golem). Botas de minerador, nível 10 (4%, Rastejador).
- 1 minério de ferro vira 1 fragmento de basalto (refino) ou 50 flechas de ferro.
- 2 carvões brilhantes viram 50 flechas incendiárias; 2 cristais azuis viram 50 flechas de vento.

## Equilíbrio (simulação, não jogo real)

Contra o Kargath, 80 lutas por linha, nível 17, equipamento da loja refinado, 12 poções grandes. O Arqueiro usa flecha incendiária.

| Personagem | Parado, sem habilidades | Desvia 70%, sem habilidades | Desvia 70%, com habilidades | Duração | Poções |
|---|---|---|---|---|---|
| Guerreiro +2 | 0% | 6% | 69% | 72 s | 11,9 |
| Guerreiro +3 | 0% | 24% | 88% | 70 s | 11,7 |
| Arqueiro +2 | 23% | 84% | 95% | 41 s | 7,1 |
| Arqueiro +3 | 40% | 86% | 93% | 40 s | 7,0 |

Sua meta era de 0% a 15% sem habilidades, de 85% a 95% com elas, 45 a 60 s e 6 a 9 poções.

- **Dentro da meta:** as vitórias com habilidades, menos o Guerreiro +2 (69%).
- **Fora da meta:** o Arqueiro vence demais sem habilidades, porque a flecha incendiária causa 150%; o Guerreiro demora mais e gasta quase todas as poções.
- **Com as peças de nível 12 em +3**, as duas classes vencem perto de 100% com habilidades.
- **Sem poção**, quase ninguém vence.

Para chegar aqui, mudei três números do seu texto: vida de 5.200 para 6.000, ataque de 82 para 86 e martelo de 160% para 240%. Com os originais, o Guerreiro +3 vencia parado 68% das lutas.

**Experiência:** do nível 10 ao 18 são cerca de 25 minutos de luta pelo Guerreiro e 18 pelo Arqueiro, sem contar viagens e mortes. A curva de experiência não mudou. Minha primeira tabela de monstros levava 16 e 12 minutos, então reduzi a experiência deles.

## Provisório e diferente do texto

- **Desenhos:** aprovados em 23/12 e já no jogo, com animação de andar, atacar, levar golpe e cair nas 8 direções ([imagem](minas/elenco_no_jogo.jpg)). O gerador trocava a mão do martelo do Kargath em três direções; nelas o jogo usa o lado oposto espelhado.
- **Raros só por missão:** as quatro peças que caem nas Minas fogem um pouco dessa regra. Podem virar prêmio do quadro de missões no módulo 3.
- **Refino:** as chances não mudaram. O minério é fundido em basalto.
- **Runas:** as runas dos monstros e a do Kargath ficaram para o módulo 3, junto com os encaixes.

## Roteiro de teste

1. Nos Campos do Sul, vá até a pedreira, no oeste. Abaixo do nível 10 a mina recusa; no 10, entra.
2. Fale com o Breno, compre um antídoto, abra o baú, guarde um item e retire.
3. Bata em um Morcego perto de outros e veja se o bando vem.
4. Lute com o Rastejador até envenenar e use o antídoto pela mochila (I).
5. No leste, ande devagar no salão: a Sentinela deve surgir de perto. Com o Arqueiro, use o Foco e veja se ela aparece antes.
6. No Kargath, desvie do martelo para o lado, use Afronta depois da Sobrecarga e fuja com os Morcegos na arena.
7. Fabrique flechas incendiárias no Dorn e compare o dano no Golem.
8. Saia, entre de novo e confira se o baú continua igual.

## O que foi conferido

- Regras e dados: 130 testes passaram. Projeto e cenas: 39.
- Equilíbrio: as 16 simulações passaram.
- Dentro do jogo passaram: Minas 5, Ramalto 5, Basatú 5, Campos 12, comportamento dos monstros 3, Arqueiro 8, progresso 18 e habilidades 6. Dois grupos falharam na primeira rodada por causa dos próprios testes (saída errada e mira longe demais) e passaram depois do ajuste.
- O executável abriu com uma cópia de um progresso antigo, sem erros no registro, e fechou normalmente.
- Depois de trocar os desenhos, repeti projeto e cenas (39) e Minas (5) e rodei cidade (15) e troca de classe (6): todos passaram.
- Ninguém jogou as Minas do começo ao fim ainda.
