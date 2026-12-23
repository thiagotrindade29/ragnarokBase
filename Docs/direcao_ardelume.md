# Direção do projeto: duas frentes (2026-12-23)

O responsável pelo produto recusou o estudo de personagem gerado por fórmula e mandou refazer a linha de pensamento. Este documento substitui o plano de três passos (personagens, cenário, interface).

## As duas frentes

| | Laboratório 2D + 3D | Pixel art 2D HD |
|---|---|---|
| Ideia | Clima e regras do MMORPG clássico: cenário 3D, personagens 2D, câmera fixa | O jogo atual em pixel art 2D, aperfeiçoado |
| Base | Versão B do ramo `art-direction-lab` | Ramo `cenario-hd` |
| Personagens | Sprites 2D em 8 direções | Sprites 2D em 8 direções |
| Produção | Cenário próprio em 3D simples | PixelLab, com revisão visual de cada peça |

As regras de combate, itens, progressão e refino já prontas servem às duas.

**Ordem definida pelo responsável em 2026-12-23:** primeiro o pixel art 2D HD, até ter uma gameplay completa. Só depois o laboratório 2D + 3D.

## Ordem

1. **Autenticidade:** um personagem aprovado que sirva de padrão para os outros.
2. **Uma cidade** em cada frente.
3. **Um campo** em cada frente.
4. NPCs, monstros e o resto.
5. **Mapas maiores.** Hoje são 48x42 (cidade) e 48x44 (campos) tiles. O tamanho novo é decidido antes de construir a cidade definitiva.

## Padrão visual dos personagens

Resumo da bíblia visual enviada em 2026-12-23:

- HD pixel art 2D artesanal: anatomia definida, roupa com volume e sobreposição, cabelo detalhado, rosto legível, contorno definido, paleta harmoniosa.
- Evitar: excesso de curvas, aparência de boneco, pouco detalhe, borrão, vetor, modelo 3D, estilos misturados.
- Oito direções. Animações: parado, andar, correr, atacar, sofrer golpe, morrer, habilidade e conjurar. Pulo é opcional.
- Escala de referência 1,25x, desenhada no tamanho final e nunca esticada. Pivô e pés sempre no mesmo ponto.
- Monstros com silhueta própria; chefes maiores.
- Só entra no jogo depois de revisão visual e aprovação.

## Autoria

- Trocar só os nomes não basta: desenhos, mapas, textos, músicas e logotipos também têm dono. Podemos usar o mesmo **tipo** de jogo e mecânicas parecidas, com arte, mapas e textos próprios.
- As imagens de outros jogos servem só para conversarmos sobre estilo. Não são enviadas ao PixelLab nem entram no repositório.
- Antes de publicar algo feito no PixelLab, conferir nos termos do serviço o que o plano contratado permite.

## PixelLab

- Ligado só na configuração local desta máquina. A chave não pode entrar no repositório.
- Conta de teste em 2026-12-23: 40 gerações, uma tarefa por vez.
- Custo: 2 a 3 gerações por personagem em 8 direções; a partir de 8 por animação em 8 direções.

## Provas do Guerreiro (2026-12-23)

Duas provas geradas no PixelLab só com texto próprio, sem enviar imagens. **A prova 2 foi aprovada pelo responsável em 2026-12-23** e passa a ser o padrão dos personagens. A prova 1 fica só como registro.

| | Prova 1 | Prova 2 |
|---|---|---|
| Proporção | cerca de 4,5 cabeças, realista | cerca de 3 cabeças, compacta |
| Tela | 88x88 | 76x76 |
| Custo | 2 gerações | 2 gerações |

![Prova 1, prova 2 e o Guerreiro atual](provas_pixellab/comparacao.png)

Montagem sobre uma captura real da cidade, não o personagem rodando no Unity:

![Montagem na cidade](provas_pixellab/montagem_cidade.png)

## Guerreiro novo no jogo (2026-12-23)

![Caminhada](guerreiro_novo/caminhada_no_jogo.gif)

![Luta real nos Campos do Sul](elenco_novo/luta_no_jogo.gif)

| Animação | Origem |
|---|---|
| Parado | Pose do PixelLab, com respiração de 1 pixel feita no nosso conversor |
| Andar, atacar, morrer | PixelLab, 8 direções. Do ataque (8 quadros) usamos 6 e da queda 5, com o impacto no quarto quadro, em 0,25 s, como a regra de combate já esperava |
| Sofrer golpe | Nossa: recuo do corpo a partir da pose parada |
| Habilidade | Nossa: usa a pose de espada erguida do ataque |
| Escudo | Nosso: desenhado em cada direção; aparece quando há escudo equipado |
| Correr, conjurar | Faltam, e o jogo ainda não usa |

Quadros originais em `Tools/PixelForge/pixellab/guerreiro`. `node Tools/PixelForge/pixellab.mjs` monta as folhas, sem redimensionar.

## Moradores (2026-12-23)

Regra do responsável: o Guerreiro é a base de estilo dos NPCs e das outras classes, não um molde. Cada um tem rosto, corpo, cabelo, roupa e postura próprios.

Guarda, ferreiro, quitandeira e maga foram **aprovados pelo responsável** e estão na cidade, no ramo `biblia-visual`.

![Quatro moradores](elenco_novo/quatro_moradores.png)

![Cidade no jogo](elenco_novo/cidade.jpg)

| Parte | Origem |
|---|---|
| Parado | Pose do PixelLab nas 8 direções, com respiração de 1 pixel feita por nós |
| Andar | Nosso (`Tools/PixelForge/moradores.mjs`): pernas e leve subida do corpo; braços, cabelo e roupa não balançam |

Limites:

- Os outros sete NPCs (caçador, viajante, criança, fazendeira, curandeira, ancião e nobre) usam o desenho anterior, aprovado em 1,25x. O contraste com os novos é visível.
- O mesmo desenho ainda serve a mais de uma pessoa: Bram e Ilse são o mesmo guarda; Pípia e Lís, a mesma quitandeira; Nerith e Orvan, a mesma maga.

Recusado antes: um elenco que só trocava cores e peças do Guerreiro (todos pareciam a mesma pessoa). Descartado: onze pessoas desenhadas só por código, abaixo da qualidade do Guerreiro.

![Tentativa descartada](elenco_novo/comparacao_npcs.png)

Testes: 125 de 125 no editor. No jogo, 54 de 55 na suíte completa; `DornRefinaPelaInterface` falhou com uma referência "inexistente" que existe na cena, e passou ao ser repetido sozinho.
