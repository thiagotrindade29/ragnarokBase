# Ardelume: MMORPG 2D em HD Pixel Art

A cidade inicial e o primeiro campo, com combate, níveis, classe, equipamentos e lojas, rodam no Unity com a direção de arte da v2 (referência visual aprovada).
Sprites, mapa, interface, nomes e emblema são originais.

## Requisitos

- Unity **6000.7.1f1** (6.7 LTS), com suporte a build Windows (Mono).
- Pacotes instalados pelo próprio Unity a partir de `Packages/manifest.json`: URP 17.7, uGUI, Test Framework e Pipeline.

## Abrir e jogar

1. Unity Hub: Add > Add project from disk > esta pasta.
2. Abra `Assets/Scenes/Solverde_City.unity` e aperte Play.

- Clique no chão para andar (segurar também funciona) e em um NPC para conversar. Esc cancela.
- Roda do mouse: zoom em 3 níveis. O jogo começa no mais afastado.
- Teclas 1 a 4: usam as habilidades aprendidas. K abre a janela para aprendê-las.
- F1 a F4, só na cidade: demonstram as animações de ataque, habilidade, dano e queda.
- A estrada do sul, no anel de luz, leva aos Campos do Sul. A vida atual vai junto.
- I abre a mochila, C abre o personagem (atributos e equipamento), Q usa a poção mais adequada e Esc fecha a janela aberta.
- No campo, clique em um monstro para perseguir e atacar. Clicar no chão interrompe o ataque. Clique em um item caído para pegá-lo.

**Solverde > Montar mapas** recria as duas cenas do zero e apaga ajustes feitos nelas à mão.

## Combate

| Monstro | Onde | Comportamento |
|---|---|---|
| Brotolho | Campina e roça | Só briga se for atacado |
| Musgorra | Lago | Só briga se for atacada; lenta e resistente |
| Espinhaço | Ruínas | Ataca quem chega perto |
| Basatú | Pedreira e rochas perto das ruínas | Guarda um território, persegue pouco e volta para casa; níveis 6 a 9 |

- A vida volta sozinha depois de 4 segundos sem lutar. Quem cai acorda na praça com a vida cheia.
- Todos os números ficam em `Assets/Resources/Data/combat.json` (vida, ataque, defesa, visão, velocidade, retorno).
- `Assets/Scripts/Rules` tem as regras puras (acerto, dano, ritmo, decisões do monstro). Esse módulo não usa a Unity, para poder rodar depois em um servidor.
- `Assets/Scripts/Combat` liga as regras às animações, aos cliques e às áreas de monstros.
- Ainda não há som nem multijogador.

As habilidades do Guerreiro estão em [Docs/habilidades_guerreiro.md](Docs/habilidades_guerreiro.md) e o refino de equipamentos, em [Docs/refino.md](Docs/refino.md).
Níveis, classe, atributos, equipamentos, lojas e gravação estão em [Docs/progressao.md](Docs/progressao.md).
O ritmo de jogo está em [Docs/relatorio_balanceamento.md](Docs/relatorio_balanceamento.md).
O que vem a seguir está em [Docs/plano_sistemas.md](Docs/plano_sistemas.md).
O estudo das bases de referência está em [Docs/referencia_bancos_dados.md](Docs/referencia_bancos_dados.md).

**Ardelume** é o nome do jogo; **Solverde** é a cidade inicial. Nomes internos do código e menus do Editor ainda dizem Solverde: [Docs/identidade_marca.md](Docs/identidade_marca.md).

## Testar

No Editor: Window > General > Test Runner, abas EditMode e PlayMode. Pela linha de comando, com o Editor aberto:

```
unity command test run --mode all --async-tests true --project-path .
unity command test status --project-path .
```

## Gerar a build Windows

Menu **Solverde > Gerar build Windows**. O jogo sai em `Build/Windows/Ardelume.exe`; distribua a pasta inteira, menos `Ardelume_BackUpThisFolder_ButDontShipItWithYourGame`.

## Câmera

`WorldView` desenha o mundo com 1 texel por pixel de arte e amplia a imagem com bordas nítidas. O zoom muda só o recorte exibido, por isso não borra.

| Nível | Altura visível | Orthographic Size |
|---|---|---|
| Afastado (padrão) | 756 px | 11,81 |
| Intermediário | 640 px | 10 |
| Aproximado (igual à v2) | 540 px | 8,44 |

A altura se ajusta em até 6% quando isso dá escala inteira na tela, e nunca mostra além do mapa.

## Direção de arte

| Item | Padrão |
|---|---|
| Tile | 32 x 32 px, 32 pixels por unidade |
| Tela de referência | 16:9, 756 px de arte na altura |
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

- `Assets/Sprites`: PNGs gerados e seus metadados (`objects.json`, `characters.json`).
- `Assets/Resources/Maps`: `solverde.json` e `campos_do_sul.json`, com terreno, objetos, NPCs, colisão, saídas e áreas de monstros.
- `Assets/Scenes`, `Prefabs`, `Animations`, `Tilemaps`, `Materials`, `Settings`: gerados pelo menu Solverde a partir da arte e do mapa.
- `Assets/Scripts`: jogo. `Assets/Editor`: importação da arte, montagem da cena e build.
- `Assets/Tests`: testes EditMode e PlayMode.
- `Docs`: capturas. `Arquivo/v1` e `Arquivo/v2`: versões anteriores, preservadas.
- `Preview/index.html`: visualização auxiliar no navegador. O jogo oficial é o do Unity.
- `Tools/PixelForge`: gerador da arte e do mapa. Usa só Node, sem dependências.

## Alterar arte ou mapa

```
node Tools/PixelForge/build.mjs            # toda a arte
node Tools/PixelForge/build.mjs house_tall # só o que casar com o filtro
node Tools/PixelForge/items.mjs            # ícones, na ordem de items.json
node Tools/PixelForge/map.mjs              # mapa da cidade; rode depois de mudar objetos
node Tools/PixelForge/field.mjs            # mapa dos Campos do Sul
node Tools/PixelForge/check.mjs            # confere PNGs, quadros e mapas
node Tools/PixelForge/render.mjs saida.png # imagem da cidade inteira; com MAPA=campos_do_sul, a do campo
```

Os sprites são desenhados a partir de formas matemáticas e gravados como PNG 2D de paleta limitada. Não há modelo 3D no jogo.
Um PNG feito à mão pode substituir qualquer sprite se mantiver o mesmo tamanho; nesse caso, não regenere aquele item.
