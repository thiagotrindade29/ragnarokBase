# Relatório para teste: os sete NPCs novos

Data: 2026-12-23. Ramo: `biblia-visual`. Não está na `main` nem no GitHub.

![Os sete e o Guerreiro](elenco_novo/sete_na_cidade.png)

## O que mudou

- **Sete desenhos novos**, aprovados pelo responsável: nobre, caçador, fazendeira, viajante, curandeira, ancião e criança. Com os quatro anteriores, todos os moradores da cidade agora seguem o estilo do Guerreiro.
- **Caminhada feita no PixelLab**, com 8 quadros em cada uma das 8 direções. A respiração parada continua nossa.
- **Sem mudança:** nomes, falas, lojas, preços, combate, experiência, monstros e mapas.

Quem usa cada desenho:

| Desenho | Moradores |
|---|---|
| Nobre | Mestra Elowen, Dama Coralie, Dalva |
| Caçador | Tarin, Sylwen, Ciro, Pescador Zeca e Batedora Yara, nos campos |
| Fazendeira | Dona Lume, Greta, Tina, Jardineira Flora, Moleira Benta, Iara, Dora |
| Viajante | Kaleb, Rurik, Joaquim, Barqueiro Nélio, Amaro |
| Curandeira | Irmã Alba, Mirela, Irmã Celeste |
| Ancião | Velho Otto, Mestre Faro, Peregrino Amon, Vovô Tião |
| Criança | Nico, Bia, Caio, Lulu |

![A praça no jogo](elenco_novo/sete_no_jogo.png)

Prévia da caminhada: [sete_andando.gif](elenco_novo/sete_andando.gif).

## O que já foi testado

- **Projeto e progresso salvo:** 30 de 30 e 7 de 7. Na primeira rodada um teste falhou porque ainda esperava o tamanho de quadro dos desenhos antigos; a regra foi atualizada e continua conferindo se algum desenho está cortado.
- **Jogados:** 7 de 7, incluindo conversar por clique com os 43 moradores, placas sem se cobrir, desempenho acima de 30 quadros e passagem entre mapas.
- **Console:** nenhum erro.
- **`Ardelume.exe`:** gerado e aberto com uma cópia do progresso do responsável; nível, ouro e refino vieram iguais.
- **Caminhadas:** as 56 foram revisadas quadro a quadro. A do viajante para a esquerda foi refeita, porque o manto e o turbante mudavam no meio.

A suíte completa fica para antes de juntar na `main`.

## Limites conhecidos

- **Rostos repetidos lado a lado:** Irmã Alba e Mirela ficam a poucos passos na praça com o mesmo desenho. Kaleb, Rurik e Joaquim também.
- **Batedora Yara e Sylwen** usam o desenho do Tarin, que é um homem.
- **Pequenas variações** de um quadro para outro, como a corda do arco do Tarin, podem ser vistas de perto.

**Gerações gastas nesta leva:** 83. Restam 1.907 das 2.000 do mês.

## Roteiro para você testar

1. Na praça, fale com a Dona Lume, a Irmã Alba e o Velho Otto. Veja se o clique pega bem no corpo.
2. Siga alguém que passeia: Sylwen e Joaquim na praça, Nico e Bia brincando, Mestre Faro. Olhe os pés: não devem deslizar nem pular.
3. Compre algo da Dona Lume, do Tarin e do Kaleb.
4. Vá ao Cais, ao Moinho e à Vila Baixa e veja os moradores de lá.
5. Nos Campos do Sul, fale com a Batedora Yara.

Anote quem ficou estranho andando e em qual direção.
