# Decisões de produto

A mais recente vem primeiro. Quem decide é o responsável pelo produto.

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

**Em aberto:** quais sistemas entram primeiro e quão perto do original eles devem ficar.
