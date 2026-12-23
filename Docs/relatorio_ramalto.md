# Relatório para teste: Ramalto nos Campos do Sul

> **Atualização:** depois deste relatório o Ramalto virou o chefe dos Campos do Sul, com outros números. Veja o [relatório do mapa novo e das regras](relatorio_campos_e_monstros.md).

Data: 2026-12-23. Ramo: `biblia-visual`. Não está na `main` nem no GitHub.

![Ramalto no jogo](elenco_novo/ramalto_no_jogo.png)

## O que mudou

- **Monstro novo:** Ramalto, nível 9, passivo. Arte e animações aprovadas pelo responsável.
- **Onde vive:** dois entre os pinheiros do canto sudoeste e um na clareira do leste. É provisório, até a Serra Clararrio existir.
- **Item novo:** broto de galhada, 60% de chance, vendido por 28 moedas. Também pode cair a poção rosa grande, 5%.
- **Fora por enquanto:** a flor-da-serra. Ela é rara, e item raro só virá de missão.
- **Batedora Yara** avisa sobre os Ramaltos.
- **Sem mudança:** curva de experiência, outros monstros, lojas e progresso salvo.

Os números são os da [ficha aprovada](ficha_primeira_leva.md): vida 240, ataque 38, defesa 9, experiência 125, volta em 16 s.

## Equilíbrio, por simulação

Guerreiro equilibrado, 30 carreiras do nível 1 ao 10, com e sem o Ramalto no mapa.

| Nível | Tempo sem ele | Tempo com ele | Insistindo nele | Dinheiro/min sem | Dinheiro/min com | Insistindo nele | Ramaltos entre as caças | Derrotas sem / com / insistindo |
|---|---|---|---|---|---|---|---|---|
| 1 | 0 min 25 s | 0 min 25 s | 0 min 25 s | 0 | 0 | 0 | 0% | 0,00 / 0,00 / 0,00 |
| 2 | 1 min 52 s | 1 min 52 s | 1 min 52 s | 0 | 0 | 0 | 0% | 0,00 / 0,00 / 0,00 |
| 3 | 3 min 08 s | 3 min 08 s | 3 min 08 s | 63 | 63 | 63 | 0% | 0,03 / 0,03 / 0,03 |
| 4 | 3 min 20 s | 3 min 20 s | 3 min 20 s | 65 | 65 | 65 | 0% | 0,00 / 0,00 / 0,00 |
| 5 | 3 min 48 s | 3 min 48 s | 4 min 06 s | 69 | 69 | 76 | 0% | 0,00 / 0,00 / 0,00 |
| 6 | 3 min 37 s | 3 min 37 s | 4 min 11 s | 77 | 77 | 86 | 0% | 0,00 / 0,00 / 0,00 |
| 7 | 3 min 51 s | 3 min 51 s | 3 min 13 s | 92 | 92 | 35 | 0% | 0,00 / 0,00 / 0,00 |
| 8 | 4 min 13 s | 4 min 13 s | 3 min 48 s | 95 | 95 | 44 | 0% | 0,00 / 0,00 / 0,00 |
| 9 | 4 min 01 s | 4 min 00 s | 3 min 52 s | 107 | 104 | 27 | 5% | 0,00 / 0,00 / 0,00 |

"Insistindo nele" é um jogador que ignora o Basatú e caça Ramalto sempre que pode.

- **Quem escolhe a caça pelo risco sobe no mesmo ritmo de antes.** A simulação só procura o Ramalto no nível 9, em 5% das lutas.
- **Quem insiste nele troca moedas por tempo:** no nível 7, sobe em 3 min 13 s em vez de 3 min 51 s, 16% mais rápido, mas ganha cerca de um terço das moedas, porque gasta muita poção. Fica dentro do limite usado no Basatú, que é de 30%.
- **Perigo igual ao da ficha:** no nível 9, perde 7% da vida com o melhor equipamento, 22% com o comprado e 44% só com a espada de treino.
- Nenhum número da ficha foi alterado.

## O que já foi testado

- **Regras e projeto:** todos os testes do projeto e das regras passaram. Três falharam na primeira rodada: dois ainda contavam 4 espécies de monstro, e o do Basatú passou a comparar só a época dele, porque o Ramalto ganhou uma comparação própria.
- **Jogados:** não ataca quem passa, revida quando provocado, morre, deixa os itens e eles podem ser pegos. Os testes do Basatú e do campo também passaram.
- **Console:** nenhum erro.
- **`Ardelume.exe`:** gerado e aberto na cidade com uma cópia do progresso do responsável; nível, ouro e refino vieram iguais. Na primeira abertura depois de gerado, a tela ainda estava vazia aos 10 segundos; na segunda, a cidade já aparecia aos 7. O Ramalto foi visto rodando no Unity, não no executável.

A suíte completa fica para antes de juntar na `main`.


## Roteiro para você testar

1. Fale com a Batedora Yara, na entrada dos Campos do Sul.
2. Vá ao canto sudoeste, depois do lago, e passe perto dos dois Ramaltos. Eles não devem atacar.
3. Bata em um. Veja a chifrada, se o clique pega bem no corpo e a queda com as folhas.
4. Pegue o broto de galhada e venda em qualquer loja: deve render 28 moedas.
5. Fuja no meio de uma luta. Ele deve desistir e voltar para casa.

Abaixo do nível 9 ele é perigoso: no nível 7, com equipamento comprado, tira uns 39% da vida por luta.
