# Cenário aprimorado (2026-12-22)

Segundo passo para levar ao jogo a direção escolhida no laboratório artístico, depois dos [personagens em 1,25x](personagens_125.md). Ramo `cenario-hd`, criado a partir de `main` (`e748d00`).

![Praça: antes em cima, depois embaixo](cenario_hd/praca_antes_e_depois.jpg)

![Campos do Sul: antes em cima, depois embaixo](cenario_hd/campos_antes_e_depois.jpg)

## O que mudou

- **Árvores:** copas em três camadas de massas, com vãos escuros, galhos e raízes à vista. Pinheiros com ramos em leque. Arbustos mais cheios.
- **Casas:** cerca de 10% mais largas e 18% mais altas, com vigas mais grossas, madeirame sob o beiral e base de pedra. O salão da guilda cresceu menos (4% e 10%).
- **Ruas:** guia de pedra na beira, com falhas e trechos cobertos pela grama; capim entre as pedras, lascas e folhas.
- **Terra:** cascalho agrupado, rachaduras finas, marcas de roda e tufos.
- **Grama:** manchas de sol e de sombra que seguem o mapa e não se repetem.
- **Sombras:** a das copas é mais longa e tem frestas de luz; construções e objetos ganharam sombra de contato no pé.
- **Translucidez:** o arbusto grande e a muda, que cobrem o personagem, agora também ficam translúcidos quando o jogador passa por trás.
- **Placas:** quando duas se encostam, a de quem está passeando sobe. As das lojas ficam no lugar.

## O que mudou de lugar na cidade

As casas ficaram maiores, então a loja de poções, a casa do sudeste, a casa de tábuas e algumas árvores mudaram de posição. A Sábia Nerith, o Nico e a Tina também se moveram um pouco, para não ficarem escondidos. Os arbustos e flores que nascem por sorteio mudaram em parte.

## O que não mudou

- Regras, atributos, experiência, drops, preços e progresso salvo.
- Nos Campos do Sul, nenhum objeto mudou de posição e nenhuma célula de colisão mudou.
- Na cidade, a área livre passou de 5.179 para 5.069 células (2% menos). Todos os moradores, lojas e a saída continuam alcançáveis com folga.
- Bancas, postes, poço, carroça e outros objetos pequenos têm o mesmo tamanho.

## Como ajustar

- Porte das árvores: número depois da semente em `FLORA`, em `Tools/PixelForge/flora.mjs`.
- Porte das casas: `big` em `Tools/PixelForge/village.mjs`.
- Posições: `Tools/PixelForge/map.mjs` (cidade) e `field.mjs` (campos).

Depois rode `node Tools/PixelForge/build.mjs`, `node Tools/PixelForge/map.mjs`, `node Tools/PixelForge/field.mjs` e o menu **Solverde > Montar mapas**. Esse menu refaz as duas cenas: ajustes feitos à mão nelas se perdem.

## Testes

| Verificação | Resultado |
|---|---|
| Testes de regras e projeto (EditMode) | 125 de 125 |
| Testes de jogo (PlayMode) | 55 de 55 |
| Desempenho na cidade, 1920x1080, no Editor | 71,5 fps, pior quadro 22,8 ms |
| Desempenho nos campos, 1920x1080, no Editor | 74,3 fps, pior quadro 33,7 ms |
| Versão Windows com este cenário | **Não gerada:** a execução foi interrompida |

Testes novos: camadas de chão presentes, nenhum caminho fechado nos dois mapas, placas que não se cobrem e arbustos altos translúcidos.

## Observações

- Copas maiores escondem um pouco mais o que está atrás. A árvore continua ficando translúcida quando o jogador passa por trás, mas não quando há só um monstro ou morador ali.
- **Defeito anterior a esta etapa, ainda aberto:** no canto sudeste dos Campos do Sul (área `rochas_sul`), metade dos pontos onde um item pode cair fica sob a barra de habilidades, e o clique pega a interface. Aproximar a câmera com a roda do mouse deve contornar, mas isso não foi testado. Correção sugerida para o passo da interface. Os testes de coleta usam agora sempre o Basatú de `pedreira_leste`; antes dependiam da ordem da cena.
- As placas só se separam umas das outras; ainda podem cobrir parte de uma casa ou de um personagem.

Mais capturas: [cidade em 1920x1080](cenario_hd/cidade_1920x1080.jpg), [salão da guilda](cenario_hd/guilda.jpg), [lado leste](cenario_hd/leste.jpg), [ruínas](cenario_hd/ruinas.jpg), [lago](cenario_hd/lago.jpg).
