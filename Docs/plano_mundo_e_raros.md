# Mundo maior e itens raros por missão

**Situação em 2026-12-23:** regras definidas pelo responsável. A cidade maior foi autorizada e construída; ver [cidade_ampliada.md](cidade_ampliada.md). Missões e Serra Clararrio ainda são proposta.

## Regras do responsável

1. **Item raro não se compra.** Só se ganha em missão difícil. NPC vende apenas o básico.
2. **O mundo precisa ser maior**, com mapa grande para explorar.
3. **A cidade central está pequena** e deve crescer.
4. **Inspiração:** o banco de dados [Divine Pride](https://www.divine-pride.net/database), para itens, NPCs, mapas e mobs.

## Como usar a inspiração

O site descreve o Ragnarok Online, que tem dono. Vale o mesmo que já combinamos para o rAthena:

| Usamos | Não usamos |
|---|---|
| Como o mundo se liga: cidade no centro, campos em volta, saídas entre mapas | Nomes, textos, imagens, músicas e desenho dos mapas |
| Que cada região tem poucos mobs, com níveis próximos | Tabelas de valores copiadas |
| Que mob, item, missão e mapa se apontam uns aos outros | Registros inteiros ou download em massa |

Os números continuam saindo das nossas simulações.

---

# Itens raros

## O que o NPC vende e o que vira raro

| Básico: continua nas lojas | Raro: sai das lojas |
|---|---|
| Espada de treino, de ferro e de aço | **Amuleto de presa** (nível 4) |
| Colete de couro e cota de malha | **Guarda-folha** (nível 6) |
| Broquel, elmo de vigia, botas de trilha, amuleto de folha | **Lâmina Clararrio** (nível 7) |
| Comidas e poções | **Peitoral Alvorecer** (nível 8) |

- Quem já tem um desses itens fica com ele.
- Materiais raros, como o núcleo mineral, continuam caindo dos mobs: são ingredientes, não equipamento pronto.
- Broquel e botas de trilha são básicos e continuam podendo cair.
- **As lojas só mudam no mesmo dia em que as missões entrarem.** Antes disso, os quatro itens ficariam impossíveis de conseguir.
- O Kaleb perde quase tudo o que vende. Ele pode virar o NPC que troca materiais raros.

## As quatro primeiras missões

| Recompensa | Quem dá | O que fazer | Por que é difícil |
|---|---|---|---|
| Amuleto de presa | Tarin | Vencer 25 Espinhaços e trazer 3 presas de marfim | Eles atacam juntos, e a presa cai 15% das vezes |
| Guarda-folha | Guarda Ilse | Vencer 12 Basatús sem cair nenhuma vez | Caiu, recomeça a contagem |
| Lâmina Clararrio | Kaleb e Dorn | Levar uma espada de aço +3 e 5 núcleos minerais | O núcleo cai 8% das vezes: em média, 62 Basatús. A espada é consumida |
| Peitoral Alvorecer | Mestra Elowen | Derrotar o Basatú Ancião, versão rara e mais forte | Uma luta de verdade, que pede preparo e poções |

- Cada recompensa é única por personagem.
- O jogo avisa o progresso na tela e guarda no save.
- O servidor poderá conferir tudo depois: a missão é um pedido aceito ou recusado, como a compra e o refino.

---

# Cidade maior

![Esboço da cidade ampliada](cidade_ampliada_esboco.svg)

| | Hoje | Proposta |
|---|---|---|
| Tamanho | 48 x 42 quadros | **96 x 84**, quatro vezes a área |
| Quanto a tela mostra da largura | 42 dos 48 quadros | 42 dos 96 |
| Atravessar andando | 12 s | 25 s |
| Moradores | 23 | cerca de 40 |
| Saídas | 1 | 3: sul, norte e leste (a leste, fechada por enquanto) |

**Por que parece pequena:** a tela mostra quase toda a largura da cidade de uma vez. Não sobra nada para descobrir.

**A cidade atual não se perde.** Ela vira a Praça Velha, no centro, com oito bairros em volta: Alto da Guilda, Jardins da Capela, Ruínas Antigas, Moinho, Mercado Grande, Cais do Rio, Porta do Sul e Vila Baixa.

- Construções novas saem do nosso gerador, no estilo atual, sem gastar PixelLab.
- Com 23 moradores, uma cidade quatro vezes maior ficaria vazia. As gerações que sobrarem do primeiro mês dão rosto aos novos.
- **Risco: desempenho.** São cerca de quatro vezes mais objetos. Será medido na sua máquina, com meta mínima de 30 quadros por segundo, antes de qualquer entrega.

# Mapa para explorar: Serra Clararrio

| | Campos do Sul | Serra Clararrio |
|---|---|---|
| Tamanho | 48 x 44 | **128 x 96**, cerca de seis vezes a área |
| Atravessar | 12 s | 33 s |
| Níveis | 1 a 7 | 9 a 13 |
| Mobs | Brotolho, Musgorra, Espinhaço, Basatú | Ramalto, Lontrisca, Carranco |
| Lugares | Lago, roça, ruínas, pedreira | Bosque de pinheiros, rio com pontes, barcos abandonados, mirante, gruta fechada para o futuro |

Os Campos do Sul ficam como estão: são a área de aprendizado, perto da cidade.

---

# Ordem

| Etapa | Entrega | Depende de |
|---|---|---|
| 1 | 7 NPCs novos e o Ramalto piloto ([ficha](ficha_primeira_leva.md)) | Plano do PixelLab |
| 2 | Cidade 96 x 84 | Aprovação deste esboço |
| 3 | Missões e saída dos raros das lojas, juntas | Etapa 2, para os NPCs já estarem no lugar certo |
| 4 | Serra Clararrio com os três mobs | Etapa 1 aprovada |
| 5 | Teste de rede com dois jogadores | Conserto do PC |

O teste de rede não deve ficar muito além daqui: cada sistema novo aumenta o que terá de ser adaptado ao servidor.
