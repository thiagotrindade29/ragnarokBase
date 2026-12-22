# Plano de sistemas: Ragnarok como essência, Ardelume como jogo

**Situação:** proposta para você escolher a ordem. Nada daqui foi implementado.

"Idêntico" aqui significa: quem jogou Ragnarok reconhece **como as coisas funcionam**. Código, números, nomes, textos e arte são nossos. O motivo está em [decisoes_produto.md](decisoes_produto.md), e as fontes, em [referencias.md](referencias.md).

## Comparação

| Sistema | A essência em Ragnarok | O que o jogo já tem | O que falta |
|---|---|---|---|
| Clicar para andar, atacar e pegar | O jogo inteiro se joga com o mouse | **Pronto** | — |
| Atributos distribuídos à mão | Seis atributos, custo crescente | **Pronto**, com custo crescente | Intelecto ainda não faz nada |
| Equipamentos | Lugares no corpo, exigência de nível e classe | **Pronto**, seis lugares | Mostrar as peças no personagem; encaixes |
| Loja, venda e itens que caem | Monstro deixa material, material vira dinheiro | **Pronto** | — |
| Comportamento dos monstros | Passivos, agressivos e territoriais | **Pronto** nos três tipos | Ajudar o vizinho, usar habilidades |
| Habilidades | Árvore por classe, energia, tempo de conjuração | Energia e cinco [habilidades do Guerreiro](habilidades_guerreiro.md) | Conjuração, magia e outras classes |
| Nível de classe | Segundo nível, que libera habilidades | Não | Tudo |
| Troca de classe | De aprendiz a especialista, com escolha | Só o Guerreiro | Outras classes e evolução |
| Elemento, raça e tamanho | A arma certa para cada monstro | Não | Tudo |
| Refino | Melhorar a peça com minério, com risco | Sim, com o Dorn, do +1 ao +5 | Garantia por falhas seguidas |
| Cartas | Monstro raramente deixa um poder para encaixar | Não | Tudo |
| Estados | Veneno, atordoamento, bênçãos | Não | Tudo |
| Missões | Caçar, entregar, conversar | NPCs só falam e vendem | Tudo |
| Armazém e transporte | Guardar itens e viajar pagando | Não | Tudo |
| Mundo | Cidades, campos, cavernas e chefes | Uma cidade e um campo | Mapas, monstros e chefes |
| Jogar junto | Grupo, troca, loja de jogador, guilda | Um jogador | Servidor e tudo que depende dele |
| Mascotes | Domar e cuidar | Não | Tudo |

## O toque atual

O que eu mudaria em relação ao original, mantendo a essência:

- **Refino sem destruir a peça.** Falhar custa material e dinheiro, não semanas de jogo.
- **Refazer atributos e habilidades** por um preço justo. Errar a distribuição não pode condenar o personagem.
- **Números visíveis:** a tela mostra o efeito antes de confirmar, como já acontece com os equipamentos.
- **Raro com garantia:** cada tentativa sem sorte aproxima um pouco do prêmio.
- **Sessões curtas valem a pena:** os níveis iniciais levam minutos, não dias.

## Ordem sugerida

| Etapa | Entrega | Por que nesta posição |
|---|---|---|
| **1. Habilidades do Guerreiro** ([feita e aprovada](habilidades_guerreiro.md)) | Energia, cinco habilidades e barra de atalhos. O Intelecto ficou reservado para uma classe de magia | É o que mais muda a sensação de jogar. Hoje o combate é só o ataque básico |
| **2. Refino com o Dorn** ([feita, aguarda aprovação](refino.md)) | Melhorar armas e armaduras com fragmento de basalto e núcleo mineral | Dá destino aos itens do Basatú e ao dinheiro que sobra depois do nível 7 |
| **3. Teste de rede** | Dois jogadores se vendo e lutando no mesmo campo, com servidor simples | É o maior risco do projeto. Quanto mais sistemas existirem antes, mais caro fica adaptar |
| **4. Elementos, tamanhos e cartas** | Fraquezas dos monstros e encaixes com nome e regras próprios | Faz a escolha do equipamento importar |
| **5. Missões e segunda região** | Missões, um mapa novo e um chefe, níveis 8 a 15 | Conteúdo para os sistemas acima |
| **6. Nível de classe e novas classes** | Arqueiro, Mago e evolução do Guerreiro | Multiplica o trabalho de arte e equilíbrio; pede sistemas estáveis |
| **7. Vida em comunidade** | Contas, grupo, troca, armazém, loja de jogador, guilda | Depende do servidor definitivo |

**Já preparado para a rede:** as regras ficam separadas da Unity, em `Assets/Scripts/Rules`, e toda mudança de progresso passa por um pedido que pode ser aceito ou recusado. Um servidor pode usar as mesmas regras.

**Minha recomendação:** começar pela etapa 1.
