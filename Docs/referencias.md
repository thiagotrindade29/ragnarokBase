# Registro das bases de referência

Toda base usada para estudo entra aqui **antes** de ser consultada. Nenhuma delas fica em `Assets`, na build ou no Git.

| Base | Origem | Licença | Para que serve | Onde está |
|---|---|---|---|---|
| Equipamentos (`item_db_equip.yml`) | Projeto rAthena, fornecido por você | GPL v3 | Campos que descrevem uma peça | Fora do projeto. Estudo em [referencia_equipamentos.md](referencia_equipamentos.md) |
| rAthena completo | Projeto rAthena, fornecido por você | GPL v3 (arquivo `LICENSE` da pasta) | Quais sistemas existem e como se relacionam | Fora do projeto. Uso em [plano_sistemas.md](plano_sistemas.md) e auditoria em [referencia_bancos_dados.md](referencia_bancos_dados.md) |
| Divine Pride (divine-pride.net/database) | Site indicado por você em 2026-12-23 | Termos não localizados; o conteúdo descreve Ragnarok Online | Como mapas, mobs, itens e missões se relacionam | Só consulta no navegador, página a página. Uso em [plano_mundo_e_raros.md](plano_mundo_e_raros.md) |

A pasta ao lado do rAthena traz clientes do jogo original e pacotes gráficos. **Está fora do escopo:** não foi aberta e não deve ser usada.

A licença do rAthena cobre o trabalho dele. Nomes, histórias e imagens de Ragnarok pertencem aos donos do jogo e não são liberados por ela.

## Regras

- **Pode:** olhar quais campos existem, como os sistemas se ligam e que problemas eles resolvem.
- **Não pode:** copiar código, scripts, textos, nomes, imagens, tabelas de valores ou registros inteiros.
- **Números:** saem das nossas simulações e dos testes no jogo, nunca da base.
- `.gitignore` recusa `item_db*.yml` e a pasta `/Referencias/`.

## Mapeamento: monstros

Versão completa, com a avaliação dos Campos do Sul, em [mapeamento_monstros.md](mapeamento_monstros.md).

Só nomes de campos. Nenhum valor foi lido para criar o Basatú; os dele vieram da sua proposta e das simulações.

| Referência | Nosso modelo (`combat.json`) | Situação |
|---|---|---|
| Identificação e nome | `id`, `name` | Próprios |
| Vida, ataque, defesa | `maxHp`, `attack`, `defense` | Existe |
| Destreza e agilidade | `accuracy`, `evasion` | Existe, direto no resultado |
| Experiência | `exp` | Existe |
| Distância de ataque e de perseguição | `range`, `sight`, `leash` | Existe; `leash` faz o monstro voltar para casa |
| Velocidade e intervalo de ataque | `speed`, `interval` | Existe |
| Comportamento | `aggressive` com `sight` curto ou longo | Passivo, territorial e agressivo |
| Itens que caem | `loot` | Existe |
| Tempo de retorno | `respawn` e as áreas do mapa | Existe |
| Nível, tamanho, raça e elemento | — | Etapa 4 do plano |
| Energia, magia e habilidades | — | Depois da etapa 1 |
| Prêmio de chefe | — | Etapa 5 |

## Mapeamento: NPCs

Versão completa em [mapeamento_npcs.md](mapeamento_npcs.md). Itens e habilidades: [mapeamento_itens.md](mapeamento_itens.md) e [mapeamento_habilidades.md](mapeamento_habilidades.md).

| Referência | Nosso modelo | Situação |
|---|---|---|
| Posição, aparência e direção | `npcs` no JSON do mapa | Existe |
| Falas em linguagem de script | `lines`: lista de falas | Existe, sem escolhas |
| Loja | `shops` em `items.json` | Existe |
| Armazém, transporte, refino e missões | — | Previstos no plano |
