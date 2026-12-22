# Mapeamento de habilidades

Parte da [auditoria](referencia_bancos_dados.md). Este documento preparou a etapa 1 do [plano](plano_sistemas.md), feita depois em [habilidades_guerreiro.md](habilidades_guerreiro.md).

## O que existe

| | `re` | `pre-re` |
|---|---|---|
| Habilidades no banco | 1.635 | 1.228 |
| — usadas por classes de jogador | 1.142 | 457 |
| Árvores de classe | 175 | 77 |
| Estados (bênçãos e males) | 1.019 | 699 |

As demais pertencem a monstros, guildas, companheiros e itens.

### Como as habilidades de jogador se dividem na `pre-re`

| Uso | Parte |
|---|---|
| Em si mesmo | 34% |
| Contra um alvo | 26% |
| Passiva | 18% |
| Em um aliado | 11% |
| No chão | 11% |

- As árvores das seis classes iniciais têm de 7 a 15 habilidades, com até quatro passos de pré-requisito.
- A árvore da classe corpo a corpo tem 10: cinco passivas, três em si mesmo e duas ofensivas. É uma classe de postura e resistência, com poucos botões.
- Sete em cada dez ligações de árvore exigem outra habilidade antes.

## Campos relevantes

| Grupo | Campos da referência | Precisamos? |
|---|---|---|
| Identidade | Nome, nível máximo | Sim |
| Alvo | Em si, inimigo, aliado, chão, passiva | Sim, sem o chão no começo |
| Alcance e área | Distância, raio, empurrão | Sim |
| Efeito | Quantidade de golpes, elemento, dano por nível | Sim, sem elemento |
| Tempo | Conjuração, espera após o uso, recarga | **Só a recarga.** Um único tempo é mais fácil de ler |
| Duração | Tempo do estado | Sim |
| Custo | Energia, vida, item, dinheiro, munição | Só energia |
| Exigência | Arma, escudo, estado | Arma e escudo |
| Interrupção | Se o golpe recebido cancela | Mais tarde, com magia |

Na `pre-re`, o ritmo vem da conjuração e da espera; quase nenhuma habilidade tem recarga própria. Na `re`, quase metade tem. O segundo caminho combina melhor com o combate atual do Ardelume.

## Habilidades de monstros

Cada linha do banco diz: em que **situação** o monstro está, qual **habilidade** usa, com que **chance**, sob qual **condição** e em **quem**.

- Quase todos os monstros selvagens têm pelo menos uma habilidade.
- A maioria das entradas não tem condição especial: é uma chance a cada momento, durante o ataque.
- As condições mais comuns entre as demais são: estar com pouca vida, ser atingido sem alcançar o inimigo e ajudar um companheiro ferido.

**Para o Ardelume:** o `MonsterMind` já separa calmo, perseguindo e voltando. Uma lista curta de reações por monstro caberia nele. Exemplo para o Basatú: endurecer a couraça quando a vida estiver baixa. É só uma ideia; não foi feita.

## Modelo proposto

```text
habilidade: id, nome, texto, ícone, classe, nível exigido, nível máximo
            uso (golpe | em si | passiva), alcance, raio
            custo de energia, recarga, duração
            efeito por nível: multiplicador de ataque ou bônus de atributo
            exige: arma | escudo | nada
estado:     id, nome, ícone, duração, bônus
reação:     situação, condição, habilidade, chance, recarga   (monstros)
```

Regras na `Solverde.Rules`, sem tela, e validadas pela `LocalAuthority`. O bônus de um estado usaria o mesmo caminho dos equipamentos.

## Proposta para o Guerreiro

Papéis, sem nome nem número. Os nomes, textos, ícones e valores serão criados para o Ardelume e validados em simulação.

| Papel | Uso | O que resolve hoje |
|---|---|---|
| Golpe forte | Inimigo | A luta tem um só ritmo |
| Golpe em volta | Área curta | Dois Espinhaços ou dois Basatús ao mesmo tempo |
| Postura de defesa, com escudo | Em si | O escudo só muda números |
| Chamar a atenção | Inimigo | Será útil em grupo |
| Recuperação melhor | Passiva | Tempo parado entre lutas |

**Antes de criar:** definir a energia e refazer as simulações dos níveis 5 a 8. Qualquer habilidade de dano acelera a experiência e muda os números de [mapeamento_monstros.md](mapeamento_monstros.md).
