# Base de referência de equipamentos

Estudo da estrutura de `db/re/item_db_equip.yml`, do rAthena, para orientar o modelo próprio de Solverde.
Aqui há só nomes de campos, contagens e conclusões. Nenhum registro, nome de item, descrição, script ou valor foi copiado.

## Licença

- O arquivo declara GPL-3.0 (versão 3 ou posterior). Incluir o arquivo ou trechos dele no jogo poderia obrigar Solverde a seguir a mesma licença.
- Os nomes, descrições e imagens de itens que a base representa pertencem ao jogo original, e a licença do rAthena não os libera.
- O arquivo continua fora deste projeto, na pasta em que você o guarda. Ele não foi copiado para `Assets`, para a build nem para o Git.
- O jogo não lê o arquivo. Por garantia, `.gitignore` recusa `item_db*.yml` e a pasta `/Referencias/`.
- Regra para o futuro: consultar a estrutura é permitido; copiar uma linha, um nome ou uma tabela de valores não é.

## Estrutura encontrada

A base tem 12.841 registros, dos quais 2.806 são armas. Boa parte do resto são trajes, itens de sombra e itens de mascote, sem equivalente em Solverde.

| Campo da referência | Significado | Presente em |
|---|---|---|
| `Id`, `AegisName`, `Name` | Número, nome interno e nome exibido | todos |
| `Type`, `SubType` | Arma ou armadura; categoria da arma (22 no total, com versões de uma e duas mãos) | todos; armas |
| `Attack`, `MagicAttack` | Ataque físico e mágico da arma | 2.798; 908 |
| `Defense` | Defesa da armadura | 3.962 |
| `Range` | Alcance em células: 1 na maioria das armas de corpo a corpo, 3 a 9 nas demais | 2.784 |
| `Weight` | Peso, em décimos | 7.098 |
| `Slots` | Encaixes para cartas, de 1 a 4 | 5.457 |
| `Locations` | Onde a peça é vestida; uma arma de duas mãos ocupa as duas | 12.647 |
| `Jobs`, `Classes`, `Gender` | Quem pode usar | 5.027; 2.315; 234 |
| `EquipLevelMin`, `EquipLevelMax` | Faixa de nível | 9.917; 23 |
| `WeaponLevel`, `ArmorLevel` | Categoria que rege o refinamento, de 1 a 5 e de 1 a 2 | 2.806; 8.813 |
| `Refineable`, `Gradable` | Se aceita refinamento e graduação | 6.955; 703 |
| `Script`, `EquipScript`, `UnEquipScript` | Efeitos especiais em uma linguagem própria | 8.886; 19; 228 |
| `Buy`, `Sell` | Preços; se falta um, o outro é calculado pela metade ou pelo dobro | 4.590 (`Buy`) |
| `Stack` | Limite de empilhamento | só na documentação do arquivo |
| `Trade`, `Flags` | Restrições de troca e marcas especiais | 2.089; 84 |

## Mapeamento para Solverde

| Referência | Solverde (`items.json`) | Situação |
|---|---|---|
| `Id`, `AegisName` | `id`: texto próprio, como `espada_ferro` | Já existia |
| `Name` e descrição | `name`, `text`, sempre originais | Já existia |
| `Type`, `Locations` | `kind`: categoria e, nas peças, o lugar onde é vestida | Ampliado: `shield`, `head`, `boots` |
| `SubType` | `type`: `espada`, `escudo`, `leve`, `pesada`, `amuleto` | **Novo** |
| `Jobs`, `Classes` | A classe lista os `type` que aceita (`gear` em `classes.json`) | **Novo** |
| Arma de duas mãos | `hands`: 2 ocupa também o lugar do escudo | **Novo**, regra pronta e testada; nenhum item usa ainda |
| `Attack`, `Defense` | `attack`, `defense` | Já existia |
| `Script` com bônus | `attributes`, `maxHp`, `evasion`, `critical`: dados, nunca código | Ampliado com `attributes` |
| `EquipLevelMin` | `level` | Já existia |
| `Buy`, `Sell` | `price` e a taxa de cada loja | Já existia |
| `Stack` | Limite único de 99 por pilha | Já existia |

### Campos avaliados e deixados de fora

Um campo sem uso no jogo confunde quem edita os dados. Estes entram junto com o sistema que os usar:

| Campo | Motivo |
|---|---|
| Ataque mágico | Não há magia nem energia |
| Peso | Não há limite de carga; a mochila é limitada por espaços |
| Alcance por arma | Todas as armas são espadas; o alcance vem da classe |
| Raridade | Não mudaria nada no jogo hoje |
| Encaixes, nível de arma, refinamento | Cartas e refinamento estão fora desta sprint |
| Nível máximo, gênero, restrições de troca | Sem uso previsto |

## Decisões de design

1. **A classe decide o que veste, não o item.** Na referência, cada item lista profissões, e uma profissão nova obriga a rever milhares de itens. Em Solverde, uma classe nova só declara os tipos que aceita.
2. **Efeitos são números, não scripts.** É mais seguro, dá para comparar peças na tela e o servidor calcula igual.
3. **Preço de venda não fica no item.** Cada comerciante tem a própria taxa, sempre menor que 1, para não haver lucro em revenda.
4. **Valores próprios.** Foram definidos por simulação contra os monstros de Solverde. Ver [relatorio_balanceamento.md](relatorio_balanceamento.md).

## Como incluir um item

1. Acrescente a linha em `Assets/Resources/Data/items.json`, com `id`, nome e descrição originais.
2. Desenhe o ícone em `Tools/PixelForge/items.mjs` e rode `node Tools/PixelForge/items.mjs`.
3. Ponha o `id` em uma loja (`items.json`) ou em um monstro (`combat.json`).
4. No Unity, use **Solverde > Montar mapas**.

Nenhum script central precisa mudar.
