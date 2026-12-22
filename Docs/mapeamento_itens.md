# Mapeamento de itens

Parte da [auditoria](referencia_bancos_dados.md). O estudo campo a campo dos equipamentos está em [referencia_equipamentos.md](referencia_equipamentos.md); aqui entram todos os itens e os sistemas em volta deles.

## O que existe

| Grupo | `re` | `pre-re` |
|---|---|---|
| Equipamentos | 12.841 | 2.017 |
| Materiais, cartas e munição | 9.828 | 2.247 |
| — dos quais cartas | 5.582 | 538 |
| Consumíveis | 6.402 | 1.905 |
| Conjuntos de peças | 5.113 | 105 |

Na `re`, 69% dos itens têm um script de efeito; na `pre-re`, 58%. Entre armas, armaduras e cartas há mais de 120 tipos de bônus na `pre-re` e quase 190 na `re`. O crescimento veio de exceções, não de mais escolhas.

## Campos relevantes

| Grupo de campos | Para que serve | No Ardelume | Situação |
|---|---|---|---|
| Identificação e nomes | Achar e mostrar o item | `id`, `name` | Existe, com valores próprios |
| Tipo e subtipo | Definir uso e lugar | `kind` | Existe; sem tipos de arma |
| Compra e venda | Preço nas lojas | `price` e a taxa de cada loja | Existe |
| Peso | Limitar a carga | Espaços: 24, com pilhas de 99 | Resolvido de outro jeito |
| Ataque, magia e defesa | Força da peça | Bônus do item | Existe, sem magia |
| Alcance | Distância do golpe | — | Quando houver arco |
| Encaixes | Lugares para cartas | — | Etapa 4 |
| Classe, sexo e nível exigidos | Quem pode usar | Nível e classe | Existe; sexo não será usado |
| Lugar no corpo | Onde se veste | Seis lugares | Existe |
| Nível da arma, permite refino | Regras de melhoria | Ganho por grau em cada peça | Feito, ver [refino.md](refino.md) |
| Aparência | Imagem no personagem | Só o escudo aparece | No [backlog](backlog.md) |
| Restrições de troca | O que não pode ser vendido ou trocado | — | Só com a parte em rede |
| Espera entre usos | Evitar uso seguido | Um segundo nas poções | Existe |
| Script de efeito | Qualquer efeito | Bônus em campos fixos | **Decisão:** continuar sem scripts |

## Refino

A ideia da referência: o equipamento sobe de grau, cada grau custa dinheiro e material, os primeiros são garantidos e os demais têm chance de falha.

Os números finais estão em [refino.md](refino.md).

| Aspecto | Referência | Ardelume |
|---|---|---|
| Quantidade de graus | 10 na `pre-re`, 20 na `re` | 5 |
| Parte garantida | De 3 a 7 graus, conforme a peça | Os 2 primeiros |
| Falha | A peça pode quebrar | Perde o material, **nunca a peça** |
| Material | Minérios por nível de arma | Fragmento de basalto e, a partir do +4, núcleo mineral |

## Cartas e conjuntos

- Cada carta entra em um tipo de peça e muda uma característica. Na `pre-re`, o grupo mais numeroso entra em armas.
- A chance mediana de uma carta cair é de 0,01%. São raridades de longo prazo, sustentadas por uma economia entre jogadores.
- No Ardelume, sem essa economia, a mesma raridade só geraria frustração. Se existirem, a proposta é: poucas, com nome e tema próprios, e chance que se possa alcançar em algumas horas.
- Conjuntos de duas peças são o caso mais comum. Um conjunto por região seria suficiente.

## Quedas

A comparação das quedas por monstro está em [mapeamento_monstros.md](mapeamento_monstros.md#quedas).

## Regras para itens novos

1. `id`, nome, texto, atributos e ícone próprios, no padrão de `Assets/Resources/Data/items.json`.
2. Nenhum número vem da biblioteca. O valor sai do papel do item e das simulações.
3. O item precisa de origem (loja ou queda) e de destino (vestir, usar, vender ou entregar).
4. Os testes de catálogo precisam passar.
