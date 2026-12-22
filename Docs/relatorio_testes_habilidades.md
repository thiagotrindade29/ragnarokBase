# Relatório de testes: habilidades do Guerreiro (2026-12-22)

Unity 6000.7.1f1, Windows, Intel HD Graphics 4000. Ramo `habilidades-guerreiro`, criado a partir de `auditoria-referencias` (`3481ffd`). Como o sistema funciona: [habilidades_guerreiro.md](habilidades_guerreiro.md).

## Resultado

| Verificação | Resultado |
|---|---|
| Testes de edição no Editor | 108 de 108, Console sem erros; as tabelas da simulação foram refeitas no fim e saíram idênticas |
| Testes jogados no Editor | 50 de 50: progressão 15, cidade 13, campo 11, habilidades 6, Basatú 5; Console sem erros |
| Progresso com habilidades aberto na build da etapa anterior | Abriu e regravou; nível, itens, moedas e equipamento iguais, habilidades descartadas |
| Progresso da etapa anterior aberto na build nova | Abriu, regravou, energia cheia e nada perdido |
| Progresso da versão 1 aberto na build nova | Migrou e regravou; a cópia `.v1` ficou idêntica ao original |
| Nomes e textos das habilidades comparados com 63.492 nomes da referência | Nenhuma coincidência |
| Progresso real do jogador durante os testes | Não foi alterado |

## Critérios

| Critério | Como foi verificado |
|---|---|
| Níveis 5 a 8 simulados antes de fixar os números | `HabilidadesNosNiveis5A8`: duas rodadas; a primeira foi descartada |
| Nenhum estilo encurta demais o caminho | `HabilidadesNaoEncurtamDemaisOsNiveis5A8` |
| Aprender exige nível, ponto e habilidade anterior | `AprenderExigeNivelPontoEHabilidadeAnterior` |
| Energia, recarga e troca pelo golpe comum | `UsarGastaEnergiaRecarregaEOcupaUmGolpe` |
| O Talho anda até o alvo e acerta mais forte | `TalhoAndaAteOAlvoEAcertaMaisForte` (cena) |
| O Giro acerta quem está perto e não quem está longe | `GiroAcertaTodosEmVolta` (cena) |
| A Guarda acaba ao tirar o escudo | `GuardaProtegeMostraOEscudoEAcabaSemEle` (cena) |
| O Brado chama e enfraquece | `BradoChamaEEnfraqueceQuemEstaPerto` (cena) |
| Pedido impossível só gera aviso | `PedidosImpossiveisSoAvisam` (cena) |
| Energia e graus atravessam a viagem; a janela ensina | `EnergiaEHabilidadesAtravessamOMapaEAJanelaEnsina` (cena) |
| Personagem antigo recebe os pontos | `ArquivoDeAntesDasHabilidadesRecebeOsPontosEEnergiaCheia` |

Nenhum teste antigo foi removido ou afrouxado.

## Capturas do jogo

Tiradas no Editor, em 1600x900, com um personagem de teste no nível 7: [Talho Firme](habilidades_talho.png), [Giro de Ferro](habilidades_giro.png), [Guarda Cerrada](habilidades_guarda.png), [Brado de Desafio](habilidades_brado.png) e [janela](habilidades_janela.png).

## Problemas encontrados e corrigidos

- **A barra de habilidades cobria a saída sul da cidade.** O clique para viajar caía na barra. Um teste da etapa do campo pegou o defeito. A barra foi para o canto direito, ao lado da poção.
- A primeira versão dos números deixava o Talho sozinho melhor que qualquer combinação.
- A Guarda continuaria ativa depois de tirar o escudo.

## Não verificado

- Mouse e teclado físicos: os testes usam entrada simulada.
- Os testes de cena rodaram no Editor. Não foram repetidos dentro de um executável nesta etapa.
- Níveis 9 a 20 com habilidades.
- A sensação de jogar: a simulação mede ritmo e risco, não diversão.
