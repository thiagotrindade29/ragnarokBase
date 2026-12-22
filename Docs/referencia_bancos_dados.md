# Auditoria da biblioteca de referência

Feita em 2026-12-22, só com leitura. Nenhum programa da pasta foi executado e nenhum arquivo dela veio para o projeto.

## Resumo

- A pasta é uma cópia **padrão do rAthena**, um servidor de código aberto. As áreas de personalização estão iguais aos modelos que vêm com ele: não há conteúdo criado para um servidor específico.
- Ela traz duas versões das mesmas regras: `pre-re`, a clássica, e `re`, a renovada. Para o nosso jogo, a `pre-re` ensina mais: é menor e combina com o combate que já temos.
- O software usa a licença GPL v3. Ela não libera nomes, histórias e imagens de Ragnarok.
- Ao lado dela há clientes do jogo original e pacotes gráficos. **Não foram abertos e não devem ser usados.**

| Documento | Assunto |
|---|---|
| [mapeamento_itens.md](mapeamento_itens.md) | Itens, cartas, refino e conjuntos |
| [mapeamento_monstros.md](mapeamento_monstros.md) | Monstros, regiões, quedas, **avaliação dos Campos do Sul e do Basatú** |
| [mapeamento_npcs.md](mapeamento_npcs.md) | NPCs, lojas, passagens e missões |
| [mapeamento_habilidades.md](mapeamento_habilidades.md) | Habilidades, árvores e estados |

## Origem e licença

| Parte da pasta | Origem | Licença | O que isso significa para nós |
|---|---|---|---|
| Bancos em YAML (`db/`) | Projeto rAthena | GPL v3 ou posterior, escrita no cabeçalho de cada arquivo | Só consulta |
| Bancos em texto (`db/`) | Projeto rAthena | Sem licença no próprio arquivo; vale a `LICENSE` da pasta | Só consulta |
| Habilidades de monstros (`mob_skill_db.txt`) | O arquivo diz que se baseia no servidor original | A mesma da pasta, mas a origem do conteúdo é do jogo comercial | Cuidado maior: só a estrutura |
| Scripts de NPC (`npc/`) | Projeto rAthena e colaboradores | A mesma da pasta; os textos vêm do jogo comercial | Não ler para escrever falas nossas |
| Código-fonte (`src/`) | Projeto rAthena | GPL v3 | Ideias, nunca trechos |
| Modelos de banco SQL (`sql-files/`) | Projeto rAthena | A mesma da pasta | Só consulta |
| Bibliotecas (`3rdparty/`) | Terceiros | Cada uma tem a sua; várias pastas não trazem o arquivo de licença | Não usamos |
| `db/GeoIP.dat` | Terceiro, sem identificação na pasta | **Não informada** | Não usar |
| `db/map_cache.dat` | Gerado a partir dos mapas do jogo original | **Conteúdo de terceiro** | Não usar |
| Programas compilados (`.exe`, `.pdb`) | Compilação de origem desconhecida | — | Não executar |

**Revisão exata:** desconhecida. A pasta não traz o histórico do Git; os arquivos têm data de 15/02/2026.

**Fora do escopo:** a pasta que contém a biblioteca também guarda executáveis do jogo original, ferramentas que os alteram e pacotes gráficos de autoria não identificada. A licença do rAthena não cobre nada disso.

Este documento registra o que os arquivos declaram. Não é um parecer jurídico.

## Formatos

| Formato | Onde | Como se organiza |
|---|---|---|
| YAML | `db/` | Cabeçalho com tipo e versão, corpo com registros e rodapé que inclui outros arquivos |
| Texto com vírgulas | `db/*.txt` | Uma linha por registro, colunas fixas |
| Script próprio | `npc/` | Uma linha de definição, separada por tabulação, e o código entre chaves |
| SQL | `sql-files/` | 56 tabelas de jogo, 10 de registro de eventos, 4 do serviço web e versões SQL dos bancos de itens e monstros |
| Binário | `db/*.dat` | Não interpretado |

Um banco é montado em camadas: índice comum, depois `re` ou `pre-re`, depois as personalizações do servidor. A última camada vence. Assim se muda um número sem editar o arquivo original.

## Bancos de dados

Quantidade de registros em cada versão das regras. "Comum" vale para as duas; zero indica um arquivo que só reúne outros ou que veio vazio.

| Arquivo | Conteúdo | Formato | Tipo e versão | `re` | `pre-re` | Comum |
|---|---|---|---|---|---|---|
| `abra_db.yml` | Sorteio de uma habilidade ao acaso | YAML | `ABRA_DB` v1 | — | 1 | 155 |
| `achievement_db.yml` | Conquistas: condição e prêmio | YAML | `ACHIEVEMENT_DB` v2 | 361 | 359 | — |
| `achievement_level_db.yml` | Níveis de pontuação das conquistas | YAML | `ACHIEVEMENT_LEVEL_DB` v1 | 20 | 20 | — |
| `attendance.yml` | Prêmio por presença diária | YAML | `ATTENDANCE_DB` v1 | — | — | — |
| `attr_fix.yml` | Tabela de vantagem entre elementos | YAML | `ATTRIBUTE_DB` v1 | 4 | 4 | — |
| `battleground_db.yml` | Arenas entre equipes | YAML | `BATTLEGROUND_DB` v1 | — | — | 5 |
| `captcha_db.yml` | Imagens do teste contra robôs | YAML | `CAPTCHA_DB` v1 | — | — | — |
| `castle_db.yml` | Fortalezas de guilda | YAML | `CASTLE_DB` v2 | 44 | 34 | — |
| `const.yml` | Constantes das outras tabelas | YAML | `CONSTANT_DB` v1 | — | — | 6 |
| `create_arrow_db.yml` | Criação de munição | YAML | `CREATE_ARROW_DB` v1 | — | — | 136 |
| `elemental_db.yml` | Espíritos invocados | YAML | `ELEMENTAL_DB` v1 | 17 | — | — |
| `enchantgrade.yml` | Graus de qualidade do equipamento | YAML | `ENCHANTGRADE_DB` v3 | 2 | — | — |
| `exp_guild.yml` | Experiência de guilda | YAML | `GUILD_EXP_DB` v1 | 49 | 49 | — |
| `exp_homun.yml` | Experiência do companheiro | YAML | `HOMUN_EXP_DB` v1 | 274 | 98 | — |
| `guild_skill_tree.yml` | Árvore de habilidades de guilda | YAML | `GUILD_SKILL_TREE_DB` v1 | 19 | 15 | — |
| `homunculus_db.yml` | Companheiros que evoluem | YAML | `HOMUNCULUS_DB` v1 | 13 | 8 | — |
| `instance_db.yml` | Masmorras particulares do grupo | YAML | `INSTANCE_DB` v2 | 78 | 4 | — |
| `item_cash.yml` | Loja com moeda paga | YAML | `ITEM_CASH_DB` v1 | — | — | — |
| `item_combos.yml` | Bônus por conjunto de peças | YAML | `COMBO_DB` v1 | 5.113 | 105 | — |
| `item_db.yml` | Índice que reúne os três arquivos de itens | YAML | `ITEM_DB` v3 | — | — | — |
| `item_db_equip.yml` | Equipamentos | YAML | `ITEM_DB` v3 | 12.841 | 2.017 | — |
| `item_db_etc.yml` | Materiais, cartas e munição | YAML | `ITEM_DB` v3 | 9.828 | 2.247 | — |
| `item_db_usable.yml` | Consumíveis | YAML | `ITEM_DB` v3 | 6.402 | 1.905 | — |
| `item_enchant.yml` | Encantamento de peças | YAML | `ITEM_ENCHANT_DB` v1 | 138 | — | — |
| `item_group_db.yml` | Grupos de sorteio de itens | YAML | `ITEM_GROUP_DB` v5 | 2.973 | 62 | — |
| `item_noequip.txt` | Peças proibidas por mapa | Texto | sem versão | 304 | 19 | — |
| `item_packages.yml` | Pacotes de itens | YAML | `ITEM_PACKAGE_DB` v2 | 79 | — | — |
| `item_randomopt_db.yml` | Atributos aleatórios de peças | YAML | `RANDOM_OPTION_DB` v1 | 249 | — | — |
| `item_randomopt_group.yml` | Grupos de atributos aleatórios | YAML | `RANDOM_OPTION_GROUP` v1 | 108 | — | — |
| `item_reform.yml` | Transformação de peças | YAML | `ITEM_REFORM_DB` v1 | 131 | — | — |
| `job_aspd.yml` | Velocidade de ataque por classe e arma | YAML | `JOB_STATS` v4 | 43 | 25 | — |
| `job_basepoints.yml` | Vida e energia por classe | YAML | `JOB_STATS` v4 | 89 | 51 | — |
| `job_exp.yml` | Experiência por nível | YAML | `JOB_STATS` v4 | 19 | 11 | — |
| `job_noenter_map.txt` | Classes proibidas por mapa | Texto | sem versão | 92 | — | — |
| `job_outfits.yml` | Roupas alternativas | YAML | `JOB_STATS` v4 | 13 | — | — |
| `job_stats.yml` | Bônus e limites de atributo por classe | YAML | `JOB_STATS` v4 | 83 | 42 | — |
| `laphine_synthesis.yml` | Troca de materiais por prêmio | YAML | `LAPHINE_SYNTHESIS_DB` v1 | 179 | — | — |
| `laphine_upgrade.yml` | Melhoria por material | YAML | `LAPHINE_UPGRADE_DB` v1 | 104 | — | — |
| `level_penalty.yml` | Ajuste de exp e queda por diferença de nível | YAML | `PENALTY_DB` v1 | 2 | — | — |
| `magicmushroom_db.yml` | Efeitos de um estado específico | YAML | `MAGIC_MUSHROOM_DB` v1 | 23 | — | — |
| `map_drops.yml` | Itens que caem por mapa | YAML | `MAP_DROP_DB` v2 | 18 | — | — |
| `map_index.txt` | Lista de mapas | Texto | sem versão | — | — | 1.295 |
| `mercenary_db.yml` | Ajudantes contratados | YAML | `MERCENARY_DB` v1 | 20 | — | 44 |
| `mob_avail.yml` | Troca da aparência de monstros | YAML | `MOB_AVAIL_DB` v1 | — | — | — |
| `mob_chat_db.yml` | Falas de monstros | YAML | `MOB_CHAT_DB` v1 | — | — | 57 |
| `mob_db.yml` | Monstros | YAML | `MOB_DB` v5 | 2.675 | 1.004 | — |
| `mob_item_ratio.yml` | Ajuste de queda por item | YAML | `MOB_ITEM_RATIO_DB` v1 | — | — | — |
| `mob_skill_db.txt` | Habilidades dos monstros e quando usam | Texto | sem versão | 14.449 | 5.494 | — |
| `mob_summon.yml` | Grupos de invocação | YAML | `MOB_SUMMONABLE_DB` v1 | 6 | 6 | — |
| `pet_db.yml` | Mascotes | YAML | `PET_DB` v1 | 107 | 57 | — |
| `produce_db.txt` | Receitas de criação | Texto | sem versão | 293 | 258 | — |
| `quest_db.yml` | Missões: prazo, alvos e quedas | YAML | `QUEST_DB` v3 | 4.821 | 2.879 | — |
| `refine.yml` | Refino: chance, custo e bônus | YAML | `REFINE_DB` v2 | 4 | 4 | — |
| `reputation.yml` | Reputação com grupos | YAML | `REPUTATION_DB` v1 | 4 | — | — |
| `reputation_group.yml` | Agrupamento de reputações | YAML | `REPUTATION_GROUP_DB` v1 | — | — | — |
| `size_fix.yml` | Dano da arma por tamanho do alvo | YAML | `SIZE_FIX_DB` v1 | 2 | 2 | 23 |
| `skill_changematerial_db.txt` | Troca de materiais por habilidade | Texto | sem versão | — | — | 74 |
| `skill_damage_db.txt` | Ajuste de dano por habilidade | Texto | sem versão | — | — | — |
| `skill_db.yml` | Habilidades | YAML | `SKILL_DB` v4 | 1.635 | 1.228 | — |
| `skill_nocast_db.txt` | Habilidades proibidas por mapa | Texto | sem versão | 158 | 104 | — |
| `skill_tree.yml` | Árvore de habilidades por classe | YAML | `SKILL_TREE_DB` v1 | 175 | 77 | — |
| `spellbook_db.yml` | Livros de magia | YAML | `READING_SPELLBOOK_DB` v1 | 10 | — | — |
| `statpoint.yml` | Pontos de atributo por nível | YAML | `STATPOINT_DB` v2 | 275 | 275 | — |
| `status.yml` | Estados: bênçãos e males | YAML | `STATUS_DB` v4 | 1.019 | 699 | — |
| `status_disabled.txt` | Estados desligados por mapa | Texto | sem versão | — | — | 403 |
| `stylist.yml` | Troca de visual | YAML | `STYLIST_DB` v1 | 7 | — | — |

Com os dois arquivos binários, são 68 arquivos. As pastas `import` e `import-tmpl` têm os mesmos nomes, sem nenhum registro.

## Relações entre os bancos

```mermaid
flowchart LR
  mapa["Mapa e áreas (npc)"] --> monstro["Monstros"]
  monstro --> item["Itens"]
  monstro --> habm["Habilidades de monstro"]
  habm --> hab["Habilidades"]
  classe["Classes e exp"] --> arvore["Árvore"]
  arvore --> hab
  hab --> estado["Estados"]
  item --> estado
  item --> refino["Refino e conjuntos"]
  missao["Missões"] --> monstro
  missao --> item
  npc["NPCs"] --> missao
  npc --> item
```

A ligação principal é **mapa → monstro → item → personagem**. O mapa diz quantos monstros existem e em quanto tempo voltam. O monstro diz quanto vale e o que deixa cair. O nosso projeto já segue esse desenho com `Maps/*.json`, `combat.json` e `items.json`.

## Atributos e fórmulas

Descrição em palavras próprias, para comparar ideias. Nada aqui é código da biblioteca.

| Tema | Referência | Ardelume hoje | Avaliação |
|---|---|---|---|
| Acerto | Diferença entre precisão e esquiva, em pontos percentuais, com mínimo e máximo | A mesma ideia: base de 85%, mínimo de 10%, máximo de 98% | **Manter.** Já é legível |
| Cercado por muitos | A partir do terceiro atacante, esquiva e defesa caem um pouco por inimigo | Não existe | **Estudar.** Impede juntar dezenas de monstros. Hoje os nossos grupos têm dois |
| Defesa | Parte em porcentagem, da armadura, e parte fixa, do atributo | Só desconto fixo | **Atenção.** O desconto fixo zera o dano dos monstros fracos: no nível 10, o Brotolho quase não fere. Rever antes do nível 12 |
| Crítico | Cresce com a sorte e cai com a sorte do alvo | Cresce com a sorte | Suficiente por enquanto |
| Esquiva perfeita | Chance separada, vinda da sorte | Não existe | Opcional; daria mais valor à Sorte |
| Custo do atributo | Sobe conforme o valor atual | Sobe a cada 8 pontos gastos | **Manter** |
| Diferença de nível | Na `re`, exp e quedas mudam conforme a distância entre jogador e monstro | Não existe | **Não é preciso agora.** No nível 8, o Brotolho já rende um terço do Basatú |
| Vários jogadores no mesmo alvo | A exp total sobe por participante, e o grupo pode dividir | Um jogador | Só com a parte em rede |
| Morte | Perde uma parte pequena da exp | Volta à cidade, sem perda | Decisão de produto; não mudar sem pedido |
| Dono do item | Prioridade por alguns segundos para quem derrotou | Um jogador | Só com a parte em rede |
| Elemento, raça e tamanho | Multiplicadores por tabela | Não existe | Etapa 4 do [plano](plano_sistemas.md), com poucos tipos |

**Curva de experiência.** Entre os níveis 5 e 8, cada nível nosso pede de 22% a 31% a mais que o anterior. Na `pre-re` são de 31% a 45%; na `re`, de 8% a 18%, do nível 6 ao 8. A nossa fica entre as duas. Isso não prova que está certa, mas não aponta nenhum erro.

## Oportunidades

| Ideia | Por que vale | Depende de | Quando |
|---|---|---|---|
| Nível visível nos monstros | A referência se organiza em torno dele; ajuda a escolher a caça | Nada | Próxima etapa curta |
| Habilidades do Guerreiro | A maior diferença entre os dois jogos hoje | Energia | Etapa 1 do plano |
| Refino com o Dorn | Dá uso ao basalto e ao núcleo mineral | Nada | [Feito](refino.md) |
| Monstro que reage: chama ajuda, muda de alvo, age com pouca vida | Dá personalidade sem aumentar números | Habilidades | Depois da etapa 1 |
| Caça a uma quantidade de monstros, pedida por um NPC | Destino para quem já tem o equipamento | Registro de missões | Etapa 5 |
| Defesa em parte percentual | Mantém os combates vivos em níveis altos | Novas simulações | Antes do nível 12 |
| Camada de ajustes por cima dos dados | Testar números sem mexer no original | Nada | Quando houver segunda região |

**Não trazer:** loja com moeda paga, dezenas de sistemas de encantamento sobrepostos, quebra definitiva do equipamento no refino e listas de centenas de itens quase iguais. São onde a referência mais cresceu e ficou mais difícil de entender.

## Como a análise foi feita

- Os números vêm de contagens e medianas calculadas sobre os arquivos. Só aparecem totais e proporções, nunca registros.
- "Monstro selvagem" é o que aparece em campo ou masmorra, dá experiência e não é chefe: 407 na `pre-re` e 664 na `re`.
- Os scripts de contagem ficaram fora do projeto. As simulações com as nossas regras estão em `Assets/Tests/EditMode/DifficultyBandTests.cs`.
