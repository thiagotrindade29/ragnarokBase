# Mapeamento de NPCs

Parte da [auditoria](referencia_bancos_dados.md). Os scripts foram **contados, não lidos como texto**: nenhuma fala, nome ou história foi consultada para criar conteúdo.

## O que existe

A pasta `npc/` se divide em regras comuns, `re` (475 arquivos) e `pre-re` (173). As contagens abaixo somam tudo.

| Tipo de definição | Quantidade | Função |
|---|---|---|
| Cópia de outro NPC | 11.788 | Reaproveita o mesmo comportamento em outro lugar |
| NPC com script | cerca de 10.500 | Conversa, serviço, missão ou evento |
| Área de monstros | cerca de 10.400 | Quais monstros aparecem, quantos e o tempo de volta |
| Regra de mapa | 6.138 | 37 regras, como proibir teleporte ou permitir luta entre jogadores |
| Passagem | cerca de 4.700 | Liga um ponto de um mapa a outro; aparece em 702 mapas |
| Loja | 469 | Lista de itens e preços; metade das lojas comuns tem até 8 produtos |

Os NPCs estão organizados por função: cidades, comércio, transporte e armazém, profissões, missões, guildas, masmorras particulares e eventos.

## Campos

| Referência | No Ardelume | Situação |
|---|---|---|
| Mapa, posição e direção | `x`, `y`, `dir` no JSON do mapa | Existe |
| Aparência | `sprite` | Existe, com arte própria |
| Nome | `name` | Existe |
| Área de toque, que dispara sem clicar | Passagens do mapa | Só para passagens |
| Caminhada | `wander` | Existe |
| Loja | `shops` em `items.json`, com taxa própria | Existe; sete lojas |
| Conversa | `lines` | Existe, sem escolhas |
| Placa de serviço | `sign` | Existe |
| Condições: nível, classe, item, missão | — | Falta |
| Efeitos: dar, receber, transportar, curar | — | Falta |

## O que os NPCs fazem

Pela frequência dos comandos, um NPC da referência quase sempre faz uma destas cinco coisas:

1. **Fala e oferece escolhas.** É, de longe, o uso mais comum.
2. **Confere uma condição:** item na mochila, etapa de missão, nível ou classe.
3. **Troca:** recebe itens ou dinheiro e devolve itens ou experiência.
4. **Transporta** para outro lugar.
5. **Muda o mundo por um tempo:** chama monstros ou inicia um evento.

Isso cabe em dados. Não precisamos de uma linguagem de script.

## Missões

| Aspecto | Referência | Para nós |
|---|---|---|
| Registro | Prazo, alvos e itens que só caem durante a missão | Mesma divisão |
| Tamanho | 2.879 na `pre-re` e 4.821 na `re`; a maioria é só marcador de etapa | Poucas e com sentido |
| Caçadas | 349 na `pre-re`, quase sempre com um tipo de alvo; mediana de 30 monstros | Medir em tempo. No nível 7, cinco Basatús já levam pouco mais de um minuto |

## Modelo proposto

Ideia de estrutura, ainda não implementada:

```text
conversa: falas, escolhas -> próxima conversa
condição: nível | classe | item e quantidade | missão e etapa
efeito:   dar item | tomar item | dar exp | dinheiro | curar | transportar | avançar missão
missão:   etapas, cada uma com alvo (monstro ou item), quantidade e texto próprio
```

Todo efeito passaria pela `LocalAuthority`, como já acontece com compra e venda. Assim, nenhuma tela dá prêmio sozinha, e a regra pode ir para um servidor depois.

## Oportunidades

| Ideia | NPC de Solverde | Depende de |
|---|---|---|
| Refino | Ferreiro Dorn | Etapa 2 do [plano](plano_sistemas.md) |
| Caçada nos Campos do Sul, com o Basatú como fecho | Guarda Bram | Missões |
| Armazém | A definir | Gravação |
| Falas que mudam com o nível | Todos | Condições |

As falas serão escritas do zero, a partir da história de Ardelume.
