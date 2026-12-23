# Personagens em 1,25x (2026-12-22)

Primeiro passo para levar ao jogo a direção escolhida no laboratório artístico: 2D HD com personagens maiores. Ramo `personagens-125`, criado a partir de `main` (`512599b`).

![Antes em cima, depois embaixo](personagens_125/antes_e_depois.jpg)

## O que mudou

- As 60 folhas de sprites de herói, NPCs e monstros foram redesenhadas em 1,25x pelo mesmo gerador, sem esticar pixels. O herói em pé passou de 48 para 60 pixels.
- A sombra dos pés, a área de clique, as placas dos NPCs, os números de dano, os avisos e as faíscas de impacto acompanham o tamanho novo.
- O escudo de luz da Guarda Cerrada cresceu junto, para cobrir o corpo todo.
- O retrato da janela do personagem mostra o corpo inteiro, e a janela ficou um pouco mais larga.

## O que não mudou

- Alcance, velocidade, atributos, experiência, drops e colisões.
- O Giro e o Brado, porque o desenho deles mostra o alcance real.
- Mapas, cenas e progresso salvo. Prédios, árvores e objetos ficam para o passo do cenário.

## Como ajustar

O tamanho fica em dois lugares que precisam ser iguais: `SCALE` em `Tools/PixelForge/characters.mjs` e `CharacterAnimator.Scale` no jogo. Um teste acusa se ficarem diferentes. Depois de mudar, rode `node Tools/PixelForge/build.mjs` e o menu **Solverde > Montar mapas**.

## Testes

Unity 6000.7.1f1, Windows, Intel HD Graphics 4000.

| Verificação | Resultado |
|---|---|
| Testes de edição | 122 de 122 (1 novo) |
| Testes jogados | 54 de 54 (2 novos) |
| Quadros de animação ligados às folhas novas | 3.080 de 3.080, nenhum cortado na borda |
| Build Windows aberta com progressos dos formatos 1 e 2 e com peças refinadas | Abriu e regravou os três, sem perder peças |
| Progresso real do jogador | Idêntico antes e depois |

Uma execução anterior dos testes de edição deixou 1 erro no Console, com todos os testes aprovados. O texto não foi guardado e ele não voltou nas execuções seguintes, então a causa não é conhecida.

## Observações

- Nas folhas de 1,25x os olhos mantêm o tamanho em pixels, então ficam um pouco menores em relação ao rosto.
- As placas "Flores da Mirela" e "Grupo p/ os campos" se encostam na praça. Já acontecia antes; pode ser corrigido no passo do cenário.

Mais capturas: [cidade](personagens_125/cidade.jpg), [cidade em 1920x1080](personagens_125/cidade_1920x1080.jpg), [combate](personagens_125/combate.jpg), [Guarda Cerrada](personagens_125/guarda.jpg), [janelas](personagens_125/janelas.jpg).
