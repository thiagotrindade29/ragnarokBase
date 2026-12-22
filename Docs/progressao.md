# Progressão do personagem

## Como funciona no jogo

- **Experiência:** cada monstro derrotado pelo jogador dá experiência. Subir de nível aumenta vida, ataque, precisão e esquiva, dá 3 pontos de atributo e recupera a vida toda. O nível máximo é 20.
- **Itens no chão:** cada monstro tem a própria tabela. Um clique faz o personagem ir buscar o item, que some depois de 60 segundos.
- **Mochila (I):** 24 espaços, até 99 unidades por pilha. O primeiro clique seleciona; clicar de novo usa ou equipa. Há botões para organizar e descartar, e o descarte pede confirmação.
- **Personagem (C):** mostra a classe, os seis lugares de equipamento, os atributos e os números de combate. Passar o mouse em **+1** mostra o efeito antes de gastar o ponto. A escolha é definitiva.
- **Equipamento:** arma, escudo, cabeça, corpo, botas e amuleto. As peças exigem nível e um tipo permitido pela classe. A peça trocada volta para a mochila. Selecionar uma peça mostra o que melhora ou piora.
- **Poções (Q):** a tecla escolhe a mais fraca que cubra a vida perdida. Com a vida cheia, nada é gasto. Há 1 segundo de intervalo entre usos.
- **Habilidades (K):** um ponto por nível, a partir do nível 2. Detalhes em [habilidades_guerreiro.md](habilidades_guerreiro.md).
- **Lojas:** a janela abre depois da última fala do comerciante. Rurik só compra cogumelos, mas paga 75% do preço; os outros pagam 50%.

| Comerciante | Vende |
|---|---|
| Pípia | Frutinha |
| Dona Lume | Pão de mel |
| Sábia Nerith | Poção rosa, poção rosa grande |
| Ferreiro Dorn | Espadas até o nível 5, escudos, elmo de vigia, colete de couro, cota de malha. Também [refina peças](refino.md) |
| Tarin | Botas de trilha, amuletos |
| Kaleb | Poção rosa grande, amuleto de presa, Lâmina Clararrio, Peitoral Alvorecer |
| Rurik | Nada; compra cogumelos |

## Dados configuráveis

| Arquivo em `Assets/Resources/Data` | Conteúdo |
|---|---|
| `combat.json` | Monstros, experiência e tabela de itens de cada um |
| `classes.json` | Classes (números iniciais, crescimento, curva de experiência, pontos por nível, tipos de equipamento), atributos e custo dos pontos |
| `skills.json` | Habilidades: exigências, custo, recarga e efeito de cada grau |
| `items.json` | Itens, preços, efeitos, nível exigido, lojas, dinheiro e itens iniciais |

A experiência para o próximo nível é `firstLevelExp × nível ^ curve`.
Ao criar um item, desenhe o ícone em `Tools/PixelForge/items.mjs`, rode esse arquivo e use **Solverde > Montar mapas**.

## Classe e atributos

O Guerreiro é a única classe. Uma classe nova é um bloco a mais em `classes.json`; as regras não mudam.

| Atributo | Cada ponto acima do inicial |
|---|---|
| Força | +1 de ataque |
| Agilidade | +1 de esquiva e golpes 1,5% mais rápidos (até um golpe a cada 0,55 s, o tempo da animação) |
| Vigor | +5 de vida e +0,5 de defesa |
| Precisão | +2 de precisão, ou 2% a mais de acerto, até o limite de 98% |
| Sorte | +1% de crítico |
| Intelecto | Nada ainda. Está nos dados para quando houver energia e magia, e não aparece na tela |

- Os números iniciais da classe já incluem os atributos iniciais. Só os pontos gastos e os das peças somam, então nada conta duas vezes.
- O custo de cada +1 começa em 1 ponto e sobe 1 a cada 8 já gastos no mesmo atributo (`costStep`).
- Bônus temporários ainda não existem, porque o jogo não tem nenhum efeito que os dê. Também não há como refazer a distribuição.

## Aparência

O Guerreiro é o protagonista desde a aprovação do visual, em 2026-12-22. Um escudo equipado aparece no sprite (`PlayerLook`); as outras peças aparecem só como ícone.
Para recuperar o protagonista anterior, abra o jogo com `Solverde.exe -protagonista-anterior`. O progresso é o mesmo; sem a opção, o Guerreiro volta.
As decisões estão em [decisoes_produto.md](decisoes_produto.md) e o que ficou para depois, em [backlog.md](backlog.md).

## Organização do código

| Pasta | Papel |
|---|---|
| `Scripts/Rules` | Regras puras, sem Unity: `Character`, `Bag`, `Shop`, `Loot`, `SaveFile`, `IProgressAuthority` |
| `Scripts/Progress` | Sessão do jogador, leitura dos dados, itens no chão |
| `Scripts/UI` | `Hud`, `Windows` (mochila e loja), `Paint` (desenho) |

### Preparação para o servidor

A interface nunca altera nível, dinheiro ou mochila. Ela envia pedidos a `IProgressAuthority`
(`Defeat`, `PickUp`, `Consume`, `Wear`, `TakeOff`, `Raise`, `Discard`, `Buy`, `Sell`) e lê o estado por `ICharacterView`, que não permite escrita.
Cada pedido usa só ids e números, e responde com um motivo de recusa (`Refusal`).

Hoje quem responde é `LocalAuthority`. Em rede, o servidor pode rodar essa mesma classe. Ainda falta, para isso:

- um cliente de rede que implemente o contrato. As respostas hoje são imediatas; em rede precisarão ser assíncronas;
- levar ao servidor a vitória, a distância até o item ou loja e a vida do personagem, que hoje são decididas no jogo.

## Gravação

- **Onde:** `%USERPROFILE%\AppData\LocalLow\Solverde\Solverde\progresso.sav`. O Editor usa `progresso_editor.sav`, separado.
- **Outro arquivo:** `Solverde.exe -progresso caminho.sav` joga com um progresso separado, útil para testes.
- **O quê:** classe, nível, experiência, pontos distribuídos e livres, vida, dinheiro, mochila e os seis lugares de equipamento. Os números de combate são recalculados pelas tabelas ao carregar; os gravados servem de consulta.
- **O que não é gravado:** a posição. O jogo sempre reabre na praça de Solverde.
- **Quando:** até 2 segundos depois de uma mudança, a cada 30 segundos, ao trocar de mapa e ao fechar.
- **Versão:** a primeira linha traz a versão do formato e uma verificação do conteúdo. Migrações entram em `GameData.ParseSave`. A versão atual é a 2.
- **Migração da versão 1:** nada se perde. O personagem vira Guerreiro e recebe para distribuir os pontos dos níveis que já tinha. O arquivo antigo fica guardado em `progresso.sav.v1`.
- **Escrita atômica:** grava em um arquivo temporário e troca de uma vez. A versão anterior fica em `progresso.sav.bak`.
- **Arquivo inválido:** é renomeado com final `.invalido`, nunca apagado, e o jogo usa a cópia. Sem cópia válida, começa um personagem novo e avisa na tela. Um arquivo de versão mais nova recebe o mesmo tratamento.
- **Se o nome do jogo mudar:** a pasta muda junto. O jogo procura o progresso na pasta antiga, copia, confere e avisa; o original não é tocado (`SaveHome.cs`). Ver [plano_migracao_nome.md](plano_migracao_nome.md).
- **Limite:** a verificação detecta danos, não trapaça. Um arquivo local pode ser editado de propósito; só um servidor resolve isso.

Para recomeçar do zero, feche o jogo e mova `progresso.sav` e `progresso.sav.bak` para outra pasta.
