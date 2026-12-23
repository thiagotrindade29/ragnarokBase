# Plano de migração do nome: Solverde para Ardelume

**Situação:** nome aprovado em 2026-12-23. Etapas 2 e 3 feitas: README, empresa, produto e executável dizem Ardelume, a partir de uma constante única em `ProjectSetup.cs`. A etapa 4 (nomes internos) e o repositório GitHub não foram mexidos. As tabelas abaixo descrevem o estado de antes da troca.

## Onde "Solverde" aparece

Contagem feita em 2026-12-22, sem diferenciar maiúsculas. Cenas e prefabs repetem o nome interno das classes; não são textos para o jogador.

| Categoria | Onde | O que fazer |
|---|---|---|
| Identidade do jogo | `README.md` (título) e `Preview/index.html` | Trocar na etapa 2 |
| Nome exibido na interface | Título do canto da tela na cidade, que é o nome do mapa; `Hud.cs`: "Clique para acordar na praça de Solverde" | **Manter:** fala da cidade |
| Nome da cidade | `Maps/solverde.json` (nome do mapa) e placa da saída dos Campos do Sul | **Manter** |
| Diálogos e textos | Mestra Elowen: "Bem-vindo a Solverde!"; uma moradora do jardim; item Guarda-folha: "O brasão é a folha de Solverde" | **Manter** |
| `CompanyName` | `ProjectSettings.asset` e `ProjectSetup.cs` | Etapa 3 |
| `ProductName` | `ProjectSettings.asset` e `ProjectSetup.cs` | Etapa 3 |
| `Application.persistentDataPath` | Calculado pela Unity: `LocalLow\Solverde\Solverde` | Muda sozinho na etapa 3; a proteção já existe |
| Cabeçalho do progresso | `SaveFile.cs`: a palavra `SOLVERDE` no início do arquivo | **Manter:** o jogador não vê, e trocar invalidaria arquivos |
| Namespaces | `Solverde`, `Solverde.Rules`, `Solverde.EditorTools`, em todos os scripts e testes | Não mexer agora |
| Assemblies | Cinco arquivos `Solverde*.asmdef` | Não mexer agora |
| Pastas e arquivos | Cena `Solverde_City.unity`, mapa `solverde.json` | **Manter:** são da cidade |
| Configuração | `EditorBuildSettings.asset` aponta para a cena da cidade | **Manter** |
| Shaders | `Solverde/SombraUnica` e `Solverde/PixelNitido` | Não mexer agora |
| Menus do Editor | "Solverde > Montar mapas" e "Gerar build Windows" | Etapa 4, opcional |
| Build | `BuildTool.cs`: `Build/Windows/Solverde.exe` | Etapa 3 |
| Ferramentas de arte | `Tools/PixelForge`: nome do mapa e da cena | **Manter** |
| Documentação | `Docs/` | Etapa 2, só onde fala do jogo |
| Histórico | `Arquivo/v1` e `Arquivo/v2` | **Nunca mudar** |
| Repositório GitHub | `ragnarokBase` | Fora do plano. O nome atual cita Ragnarok; convém decidir isso antes de divulgar o jogo |

| Pasta | Ocorrências | Arquivos |
|---|---|---|
| Assets/Scripts | 57 | 36 |
| Assets/Editor | 23 | 6 |
| Assets/Tests | 34 | 11 |
| Assets/Resources | 10 | 4 |
| Assets/Materials | 2 | 2 |
| Assets/Scenes e Prefabs | 473 | 93 |
| ProjectSettings | 3 | 2 |
| Tools | 11 | 4 |
| Docs, Preview e README | 33 | 6 |
| Arquivo | 69 | 31 |

## Proteção dos progressos (pronta)

Trocar `CompanyName` ou `ProductName` muda a pasta de gravação, e sem cuidado o jogador abriria um personagem vazio. `SaveHome.cs` evita isso:

- Ao abrir, se a pasta nova não tem progresso, procura nas pastas antigas da lista `FormerHomes`, em `Progress.cs`. `Solverde/Solverde` já está lá.
- Copia o progresso, o `.bak` e as cópias `.v1`, e confere cada arquivo byte a byte.
- **Nunca apaga nem altera o original.**
- Se a cópia falhar, avisa e continua usando o arquivo antigo.
- Se o progresso antigo estiver estragado, avisa e guarda o arquivo.
- Uma cópia interrompida recomeça na abertura seguinte. Um progresso novo nunca é substituído pelo velho.

Desde a troca do nome, isso entra em ação na primeira abertura do jogo novo.

### Como foi testado

Gerei uma build temporária com o nome trocado e usei cópias de progressos em pastas de teste. A lista de pastas antigas foi trocada só nessa build, para o progresso real ficar fora do teste.

| Teste | Resultado |
|---|---|
| Cópia de um progresso atual (nível 6) | Chegou idêntica à pasta nova; segunda abertura sem mudanças |
| Progresso da versão 1 (nível 5) | Carregou como Guerreiro, com itens, dinheiro e equipamentos, e foi regravado na pasta nova |
| Arquivos na pasta antiga | Iguais antes e depois |
| Casos de erro | Sete testes automáticos em `SaveHomeTests.cs` |

A build e as pastas de teste foram apagadas.

## Etapas

1. **Aprovação.** Fazer a pesquisa de marca descrita em [identidade_marca.md](identidade_marca.md) e aprovar o nome.
2. **Textos.** README, documentos e telas novas (menu e login). Sem risco para o progresso.
3. **Nome do produto.** Trocar `CompanyName`, `ProductName` e o nome do executável, tudo no mesmo commit.
   - Trocar também em `ProjectSetup.cs`. Ele grava "Solverde" de novo quando os mapas são remontados e desfaria a mudança em silêncio.
   - Criar uma constante única com o nome do jogo, para isso não se repetir.
   - Testar com uma cópia de um progresso real antes de distribuir.
4. **Nomes internos (opcional).** Menus, namespaces, assemblies e shaders. O jogador não vê, e o risco de quebrar cenas é maior. Só vale numa etapa própria.

**Para desfazer a etapa 3:** voltar os nomes antigos. O jogo reencontra o progresso original na pasta de sempre, mas o que foi jogado com o nome novo fica na pasta nova.
