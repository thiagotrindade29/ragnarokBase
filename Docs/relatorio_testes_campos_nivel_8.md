# Relatório de testes: Campos do Sul até o nível 8 (2026-12-22)

Unity 6000.7.1f1, Windows, Intel HD Graphics 4000. Ramo `campos-nivel-8`, criado a partir de `guerreiro-inicial` (`b1b42d3`).

## Resultado

| Verificação | Resultado |
|---|---|
| Testes de edição no Editor | 96 de 96, Console sem erros |
| Testes jogados no Editor | 44 de 44: progressão 15, cidade 13, campo 11, Basatú 5 |
| Testes jogados em um executável Windows de teste | 44 de 44 |
| Build final aberta com um progresso da versão 1 | Migrou sem perdas, regravou e reabriu; a cópia `.v1` ficou idêntica ao original |
| Troca de nome com cópia de progresso | Progresso encontrado, carregado e regravado; original intacto. Ver [plano_migracao_nome.md](plano_migracao_nome.md) |
| Progresso real do jogador durante os testes | Não foi alterado |

## Critérios de aceite

| Critério | Como foi verificado |
|---|---|
| Basatú com 5 animações em 8 direções | `ProjectTests`, caso `mob_basatu`; [folha de sprites](basatu_folha.png) |
| Quatro territórios, um monstro em cada, longe da saída e sem invadir as outras áreas | `CadaUmGuardaUmTerritorioLongeDaSaida` (cena); [mapa](basatu_mapa.png) |
| Só ataca quem invade, persegue pouco e volta para casa | `BasatuPlayTests` (cena) |
| Monstros não reaparecem uns sobre os outros | `MonsterArea.Crowded`; a distância mínima é de 1,6 quadro |
| Itens, experiência e venda ao Dorn | `BasatuPlayTests` e `ProgressPlayTests` (cena) |
| Níveis 5 a 8 comparados em todos os cenários | `CamposDoSulComESemOBasatu`; [144 cenários](balanceamento_cenarios.md) |
| Caça real no nível 7 | `CacaRealNoNivel7`, com Basatú e Espinhaço |
| Progresso preservado se o nome mudar | Sete testes em `SaveHomeTests` e a build renomeada |
| Monstros antigos, Guerreiro e gravação | Testes das etapas anteriores, todos mantidos |

Dois testes antigos esperavam três monstros e agora esperam quatro. Nenhum foi removido.

## Capturas do jogo

Tiradas no Editor, em 1600x900, com um personagem de teste no nível 7.

- [Basatús no campo](basatu_campo.png)
- [Guerreiro acertando um Basatú](basatu_combate.png)
- [Basatú atacando](basatu_ataque.png)

O [mapa das áreas](basatu_mapa.png) é um desenho feito a partir dos dados do jogo, não uma captura.

## Problemas encontrados e corrigidos

- Um território do Basatú encostava na área dos Espinhaços. Foi afastado.
- Um monstro podia reaparecer em cima de outro. Agora o jogo procura outro ponto da área.
- Os valores propostos para o Basatú não melhoravam o nível 7. Foram ajustados.

## Não verificado

- A carreira inteira do nível 1 ao 8 na cena real: do nível 3 em diante foi simulada, com caça real só no nível 7.
- Monstros em perseguição ainda podem se cruzar por alguns instantes. A distância mínima vale só para o ponto em que aparecem.
- Mouse e teclado físicos: os testes usam entrada simulada.
- A disponibilidade do nome Ardelume: nenhuma pesquisa foi feita.
- O log da build ainda mostra `Failed to create ID3D11Fence`, um aviso da placa de vídeo que já ocorria nas etapas anteriores.
