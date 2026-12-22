# Relatório de testes: refino com o Dorn (2026-12-22)

Unity 6000.7.1f1, Windows, Intel HD Graphics 4000. Ramo `refino-equipamentos`, criado a partir de `main` (`e159730`). Como o sistema funciona: [refino.md](refino.md).

## Resultado

| Verificação | Resultado |
|---|---|
| Testes de edição no Editor | 121 de 121, Console sem erros; as tabelas da simulação foram refeitas no fim e saíram idênticas |
| Testes jogados no Editor | 52 de 52, Console sem erros |
| Progresso das versões 1 e 2 aberto na build nova | Abriu e regravou, sem perder peças; a cópia `.v1` ficou idêntica ao original |
| Progresso refinado aberto na build nova | Abriu e regravou com os mesmos graus |
| Progresso refinado aberto na build da etapa anterior | Abriu e regravou com todas as peças; só os graus foram descartados |
| Nomes e textos comparados com 63.492 nomes da referência | Nenhuma coincidência |
| Progresso real do jogador durante os testes | Não foi alterado |

## Critérios

| Critério | Como foi verificado |
|---|---|
| Níveis 5 a 8 simulados antes de fixar os números | `RefinoNosNiveis5A8`; três conjuntos de números descartados |
| O refino não muda demais o ritmo | `RefinoMantemORitmoDosNiveis5A8` |
| Falha nunca tira a peça nem o grau | `FalhaCobraMasNuncaTiraAPecaNemOGrau` |
| Pedido inválido não gasta nada | `PedidosInvalidosNaoGastamNada` |
| Mochila cheia: tudo ou nada | `NaMochilaMelhoraUmaSoEExigeLugar`, `PassarGrauComMochilaCheiaEhTudoOuNada` |
| O grau passa para a peça nova sem criar cópia | `GrauPassaParaAPecaNovaSemSobrarCopia` |
| Peça mais nova sempre ganha da antiga no mesmo grau | `PecaNovaEhMelhorQueAAntigaNoMesmoGrau` |
| Graus gravados e lidos; arquivo antigo ou inválido não perde peças | `GrausVoltamDoArquivo`, `ArquivoSemRefinoOuComGrauInvalidoNaoPerdePecas` |
| Refinar, falhar, passar o grau e confirmar venda por cliques | `DornRefinaPelaInterface` (cena) |
| Só o Dorn refina | `SoODornTemBancadaDeRefino` (cena) |

Um teste antigo mudou: `TodaPecaTemRequisitoPrecoIconeEOrigem` agora procura a origem da peça comum, porque peça refinada não é vendida nem cai de monstro.

## Capturas do jogo

Tiradas no Editor, em 1600x900, com um personagem de teste no nível 7: [bancada](refino_bancada.png), [passar o grau](refino_passar_grau.png), [resultado](refino_resultado.png) e [loja](refino_loja.png). A tela também foi conferida em 1280x720.

## Não verificado

- Mouse e teclado físicos: os testes usam entrada simulada.
- Os testes de cena rodaram no Editor, não dentro do executável. Na build foram conferidos só o início e a gravação.
- Carreiras longas com os graus +3 a +5 e níveis acima do 9.
- A sensação de jogar: a simulação mede ritmo e risco, não diversão.
