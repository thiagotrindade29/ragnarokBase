# Decisões de produto

A mais recente vem primeiro. Quem decide é o responsável pelo produto.

## 2026-12-22: balanceamento aprovado e auditoria da referência

**Decisão:** a etapa de balanceamento dos Campos do Sul e o Basatú estão aprovados.

- A aprovação não incluiu merge em `main` nem envio ao GitHub. O trabalho continua no ramo `campos-nivel-8`.

**Decisão:** antes de criar conteúdo novo, a biblioteca de referência passa por uma auditoria. O resultado está em [referencia_bancos_dados.md](referencia_bancos_dados.md) e nos quatro mapeamentos ligados a ele.

- Nenhum registro é copiado ou importado. Identificadores, nomes, textos, atributos e arte novos são sempre do Ardelume.
- As regras de experiência e o balanceamento não mudam antes de os resultados serem apresentados. Nada mudou nesta etapa.

**Em aberto:** as recomendações de [mapeamento_monstros.md](mapeamento_monstros.md#recomendações) que dependem de aprovação.

## 2026-12-22: Campos do Sul até o nível 8 e proposta de novo nome

**Decisão:** o mapa atende os níveis 1 a 8, com um quarto monstro, o Basatú. A curva de experiência não muda sem evidência de que é preciso.

- Os valores iniciais do Basatú eram um ponto de partida e foram ajustados por simulação e teste. O motivo de cada um está no [relatório](relatorio_balanceamento.md).
- O trabalho está no ramo `campos-nivel-8`. Merge em `main` e envio ao GitHub dependem de autorização.

**Decisão:** Solverde deixa de ser tratado como nome definitivo do produto e continua como nome da cidade.

- **Ardelume** é a proposta principal, com o subtítulo provisório "Crônicas do Primeiro Reino". Aprovado depois, em 2026-12-23; a pesquisa de marca ainda falta. Ver [identidade_marca.md](identidade_marca.md).
- Nada é renomeado nesta etapa, nem repositório, assemblies ou namespaces. Ver [plano_migracao_nome.md](plano_migracao_nome.md).
- Antes de qualquer troca, o jogo precisa encontrar o progresso antigo. Isso já está feito.

**Decisão:** toda base de referência é registrada em [referencias.md](referencias.md) antes do uso.

**Em aberto:** a ordem dos próximos sistemas, proposta em [plano_sistemas.md](plano_sistemas.md).

## 2026-12-22: Guerreiro como protagonista padrão

**Decisão:** aprovado. O Guerreiro é o visual padrão de Solverde, inclusive para personagens novos.

- O protagonista anterior fica guardado como recuperação: `Solverde.exe -protagonista-anterior` o traz de volta sem mexer no progresso.
- Progressos existentes continuam valendo. Os da versão 1 são migrados e o arquivo antigo fica em `progresso.sav.v1`.
- Atributos, equipamentos, as oito direções e as seis animações não mudam.
- Mostrar no personagem todas as peças equipadas vai para o [backlog](backlog.md). Hoje só o escudo aparece.
- A alternativa de recuperação foi feita no ramo `guerreiro-inicial`. Merge em `main` e envio ao GitHub dependem de nova autorização.

**Observação:** antes desta mensagem, a troca do protagonista já tinha ido para a `main` e para o GitHub (`fdba2dc`), com autorização dada na conversa.

## 2026-12-22: rAthena como base de consulta das mecânicas

**Decisão:** o jogo deve ter a mesma essência de sistemas de Ragnarok Online, com toque atual e o visual próprio de Solverde. A pasta local do rAthena serve só para consulta.

Enquanto o alcance desta decisão não for detalhado, continuam valendo os limites da etapa de equipamentos:

- não copiar código, tabelas, nomes, textos, scripts nem imagens;
- não colocar arquivos do rAthena em `Assets`, na build ou no repositório, que é público;
- escrever regras e números próprios, testados com os monstros de Solverde.

**Motivos:** o rAthena usa a licença GPL v3. Copiar código ou dados dele pode obrigar Solverde a adotar a mesma licença. Nomes, personagens e arte de Ragnarok pertencem aos donos do jogo.

**Em aberto:** quais sistemas entram primeiro e quão perto do original eles devem ficar. Há uma proposta em [plano_sistemas.md](plano_sistemas.md).

## 2026-12-22: auditoria da referência aprovada e início das habilidades

**Decisão:** a [auditoria da biblioteca de referência](referencia_bancos_dados.md) foi aprovada. A etapa seguinte são as [habilidades do Guerreiro](habilidades_guerreiro.md), com os níveis 5 a 8 simulados antes de fixar os números.

- Um único tempo de recarga por habilidade, sem conjuração nem espera extra.
- Energia própria do Guerreiro, sem depender do Intelecto, que continua reservado.
- Curva de experiência e monstros sem alteração.
- Feita no ramo `habilidades-guerreiro`. Merge em `main` e envio ao GitHub dependem de nova autorização.

**Resultado:** etapa aprovada pelo responsável do produto em 2026-12-22. A aprovação não incluiu merge nem envio.

## 2026-12-22: início do refino com o Dorn

**Decisão:** o responsável do produto mandou começar a etapa 2 do plano, o [refino de equipamentos](refino.md).

- Cinco graus, os dois primeiros garantidos. A falha custa material e moedas, nunca a peça nem o grau.
- O grau passa da peça antiga para a nova, para que refinar cedo não seja desperdício.
- Curva de experiência, monstros e drops sem alteração.
- Feita no ramo `refino-equipamentos`. Merge em `main` e envio ao GitHub dependem de nova autorização.

**Resultado:** etapa aprovada pelo responsável do produto em 2026-12-22. A aprovação não incluiu merge nem envio.

## 2026-12-22: personagens em 1,25x

**Decisão:** depois do laboratório artístico (ramo `art-direction-lab`), o responsável do produto escolheu o 2D HD aprimorado com personagens em 1,25x e mandou começar pelos [personagens](personagens_125.md).

- Regras, balanceamento, mapas e progresso salvo sem alteração.
- O cenário e a interface são passos seguintes, cada um com aprovação própria.
- Feita no ramo `personagens-125`. Merge em `main` e envio ao GitHub dependem de nova autorização.

**Resultado:** etapa aprovada pelo responsável do produto em 2026-12-22. A aprovação não incluiu merge nem envio.

## 2026-12-22: cenário aprimorado

**Decisão:** com os personagens em 1,25x aprovados e publicados, o responsável do produto mandou começar o [cenário](cenario_hd.md): árvores, casas, caminhos e sombras nos dois mapas.

- Regras, balanceamento e progresso salvo sem alteração. A circulação foi conferida nos dois mapas.
- A interface é o passo seguinte e tem aprovação própria.
- Feita no ramo `cenario-hd`. Merge em `main` e envio ao GitHub dependem de nova autorização.

## 2026-12-23: duas frentes e recomeço dos personagens

**Decisão:** o responsável do produto recusou o estudo de personagem gerado por fórmula e definiu [duas frentes](direcao_ardelume.md): laboratório 2D + 3D e pixel art 2D HD com apoio do PixelLab. Recomeçar por uma cidade e um campo; NPCs e o resto depois; mapas maiores mais adiante.

- O cenário do ramo `cenario-hd` ainda não foi aprovado nem recusado.
- **Guerreiro aprovado:** a prova 2 do PixelLab (compacta, cerca de 3 cabeças) é o padrão dos personagens.
- **Ordem:** primeiro o pixel art 2D HD até uma gameplay completa; depois o laboratório 2D + 3D.
- **PixelLab de lado:** depois do ataque e da queda do Guerreiro, nada mais é gerado nele. Todo o resto é feito por nós a partir do Guerreiro aprovado.
- **Guerreiro novo oficial** no ramo `biblia-visual`.
- **NPCs e classes:** o Guerreiro é a base de estilo, não um molde. Cada um tem rosto, corpo, cabelo, roupa e postura próprios. O elenco que só recoloria o Guerreiro foi recusado.
- **Quatro moradores aprovados:** guarda, ferreiro, quitandeira e maga, gerados no PixelLab com autorização pontual (8 gerações). Os outros sete NPCs mantêm o desenho anterior até nova decisão.
- **Nome do jogo: Ardelume**, aprovado em 2026-12-23. Solverde continua sendo a cidade. Pesquisa de marca pendente.
- **Testes:** checagem rápida e relatório em cada etapa; a jogabilidade é testada pelo responsável. A suíte completa fica para antes de juntar na `main`.

## 2026-12-23: Aprendiz, nível de classe e troca para Guerreiro

**Decisão:** o responsável do produto pediu a progressão de Aprendiz a Guerreiro, o conjunto completo de habilidades e golpes com mais peso. Detalhes no [relatório](relatorio_aprendiz_guerreiro.md).

- Todo personagem novo começa Aprendiz; quem já jogava continua Guerreiro, sem perda.
- Nomes, textos e números próprios. Troca de itens e grupo esperam o multiplayer.
- Outras classes só depois que este ciclo for validado.
- **Desenho próprio do Aprendiz** pedido no PixelLab, no estilo do Guerreiro. Versão parada aprovada em 2026-12-23; animações (andar, atacar, cair e sentar) feitas e no jogo na mesma data, à espera do teste do responsável.
- **Sprites de Ragnarok não entram no projeto**, mesmo os baixáveis de sites de fãs: são arte protegida e o repositório é público. Servem só para saber que poses uma classe precisa.
- **Troca de classe exige gastar todos os pontos de habilidade.** A janela de habilidades ganhou rascunho com Aplicar, e a barra, oito atalhos por arrasto.
