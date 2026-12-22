# Progressão do personagem

## Como funciona no jogo

- **Experiência:** cada monstro derrotado pelo jogador dá experiência. Subir de nível aumenta vida, ataque, defesa, precisão e esquiva, e recupera a vida toda. O nível máximo é 20.
- **Itens no chão:** cada monstro tem a própria tabela. Um clique faz o personagem ir buscar o item, que some depois de 60 segundos.
- **Mochila (I):** 24 espaços, até 99 unidades por pilha. O primeiro clique seleciona; clicar de novo usa ou equipa. Há botões para organizar e descartar, e o descarte pede confirmação.
- **Equipamento:** arma, corpo e amuleto. Algumas peças exigem nível.
- **Poções (Q):** a tecla escolhe a mais fraca que cubra a vida perdida. Com a vida cheia, nada é gasto. Há 1 segundo de intervalo entre usos.
- **Lojas:** a janela abre depois da última fala do comerciante. Rurik só compra cogumelos, mas paga 75% do preço; os outros pagam 50%.

| Comerciante | Vende |
|---|---|
| Pípia | Frutinha |
| Dona Lume | Pão de mel |
| Sábia Nerith | Poção rosa, poção rosa grande |
| Ferreiro Dorn | Espadas, colete de couro, cota de malha |
| Tarin | Amuletos |
| Kaleb | Poção rosa grande, amuleto de presa |
| Rurik | Nada; compra cogumelos |

## Dados configuráveis

| Arquivo em `Assets/Resources/Data` | Conteúdo |
|---|---|
| `combat.json` | Atributos do herói, crescimento por nível, curva de experiência, monstros, experiência e tabela de itens de cada um |
| `items.json` | Itens, preços, efeitos, nível exigido, lojas, dinheiro e itens iniciais |

A experiência para o próximo nível é `firstLevelExp × nível ^ curve`.
Ao criar um item, desenhe o ícone em `Tools/PixelForge/items.mjs`, rode esse arquivo e use **Solverde > Montar mapas**.

## Organização do código

| Pasta | Papel |
|---|---|
| `Scripts/Rules` | Regras puras, sem Unity: `Character`, `Bag`, `Shop`, `Loot`, `SaveFile`, `IProgressAuthority` |
| `Scripts/Progress` | Sessão do jogador, leitura dos dados, itens no chão |
| `Scripts/UI` | `Hud`, `Windows` (mochila e loja), `Paint` (desenho) |

### Preparação para o servidor

A interface nunca altera nível, dinheiro ou mochila. Ela envia pedidos a `IProgressAuthority`
(`Defeat`, `PickUp`, `Consume`, `Wear`, `TakeOff`, `Discard`, `Buy`, `Sell`) e lê o estado por `ICharacterView`, que não permite escrita.
Cada pedido usa só ids e números, e responde com um motivo de recusa (`Refusal`).

Hoje quem responde é `LocalAuthority`. Em rede, o servidor pode rodar essa mesma classe. Ainda falta, para isso:

- um cliente de rede que implemente o contrato. As respostas hoje são imediatas; em rede precisarão ser assíncronas;
- levar ao servidor a vitória, a distância até o item ou loja e a vida do personagem, que hoje são decididas no jogo.

## Gravação

- **Onde:** `%USERPROFILE%\AppData\LocalLow\Solverde\Solverde\progresso.sav`. O Editor usa `progresso_editor.sav`, separado.
- **Outro arquivo:** `Solverde.exe -progresso caminho.sav` joga com um progresso separado, útil para testes.
- **O quê:** nível, experiência, atributos, vida, dinheiro, mochila e equipamento. Os atributos são recalculados pelas tabelas ao carregar; os gravados servem de consulta.
- **O que não é gravado:** a posição. O jogo sempre reabre na praça de Solverde.
- **Quando:** até 2 segundos depois de uma mudança, a cada 30 segundos, ao trocar de mapa e ao fechar.
- **Versão:** a primeira linha traz a versão do formato e uma verificação do conteúdo. Migrações entram em `GameData.ParseSave`.
- **Escrita atômica:** grava em um arquivo temporário e troca de uma vez. A versão anterior fica em `progresso.sav.bak`.
- **Arquivo inválido:** é renomeado com final `.invalido`, nunca apagado, e o jogo usa a cópia. Sem cópia válida, começa um personagem novo e avisa na tela. Um arquivo de versão mais nova recebe o mesmo tratamento.
- **Limite:** a verificação detecta danos, não trapaça. Um arquivo local pode ser editado de propósito; só um servidor resolve isso.

Para recomeçar do zero, feche o jogo e mova `progresso.sav` e `progresso.sav.bak` para outra pasta.
