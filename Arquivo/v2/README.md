# Solverde: MMORPG 2D em HD Pixel Art

Segunda versão da cidade inicial (v2), **aguardando avaliação da direção artística**. A v1 continua jogável em `Arquivo/v1/Preview/index.html`.
Imagens em `Docs/`: `comparacao_v1_v2.png`, `v2_mapa.png`, `v2_praca.png`, `v2_jardim.png`.
O clima vem dos MMORPGs clássicos. Sprites, mapa, interface, nomes e emblema são originais.

## Ver agora, sem Unity

Abra `Preview/index.html` com duplo clique. O preview usa os mesmos PNGs e o mesmo mapa do projeto Unity.

- Clique no chão para andar (segurar também funciona) e em um NPC para conversar.
- Teclas 1 a 4: ataque, habilidade, dano e queda.

## Abrir no Unity

> O projeto ainda não foi executado no Unity. Os scripts só foram compilados fora dele; a cena, a câmera e as luzes precisam ser conferidas na primeira abertura.

1. Instale o Unity 6 (6000.x) pelo Unity Hub.
2. No Hub: Add > Add project from disk > esta pasta. Se a versão exata não existir, escolha a sua 6000.x.
3. Na primeira abertura a cena é montada sozinha em `Assets/Scenes/Solverde.unity`. Abra a cena e aperte Play.
4. Para remontar: menu **Solverde > Montar cidade inicial**. Isso recria a cena do zero.

## Direção de arte

| Item | Padrão |
|---|---|
| Tile | 32 x 32 px, 32 pixels por unidade |
| Tela de referência | 960 x 540, ampliada sem suavização |
| Perspectiva | Top-down 3/4, piso e fachadas alinhados ao pixel |
| Personagem | Cerca de 50 px de altura, 8 direções |
| Paleta | Rampas de 7 tons: sombra fria, luz quente (`Tools/PixelForge/core.mjs`) |
| Luz | Vem do alto à esquerda; sombras caem para a direita |

Ordem das direções nos spritesheets, de cima para baixo: S, SW, W, NW, N, NE, E, SE.

## Camadas (Sorting Layers)

Objetos planos (lago, escada) ficam em `VegetacaoBaixa`, sob os personagens. Copas e telhados ficam translúcidos quando o jogador passa atrás.

`Piso` > `Caminhos` > `VegetacaoBaixa` > `Sombras` > `Mundo` > `Superiores` > `Efeitos`

Objetos e personagens ficam juntos em `Mundo` de propósito: a ordem entre eles muda conforme a posição dos pés
(`YSort`). Em camadas separadas, o personagem ficaria sempre na frente ou sempre atrás das árvores.
Na hierarquia da cena, construções, vegetação, objetos, personagens, colisões e áreas de monstros são grupos separados.

## Pastas

- `Assets/Art`: PNGs gerados e seus metadados (`objects.json`, `characters.json`).
- `Assets/Resources/Maps/solverde.json`: terreno, objetos, NPCs, colisão e áreas de monstros.
- `Assets/Scripts`: jogo. `Assets/Editor`: importação da arte e montagem da cena.
- `Tools/PixelForge`: gerador da arte e do mapa. Usa só Node, sem dependências.

## Alterar arte ou mapa

```
node Tools/PixelForge/build.mjs            # toda a arte
node Tools/PixelForge/build.mjs house_tall # só o que casar com o filtro
node Tools/PixelForge/map.mjs              # mapa; rode depois de mudar objetos
node Tools/PixelForge/check.mjs            # confere PNGs, quadros e mapa
node Tools/PixelForge/render.mjs saida.png # imagem do mapa inteiro, sem navegador
```

Os sprites são desenhados a partir de formas matemáticas e gravados como PNG 2D de paleta limitada. Não há modelo 3D no jogo.
Um PNG feito à mão pode substituir qualquer sprite se mantiver o mesmo tamanho; nesse caso, não regenere aquele item.
