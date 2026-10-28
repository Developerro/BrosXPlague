# Bros X Plague

Jogo cooperativo assimétrico para 2 jogadores (Examinador e Carregador), projeto da faculdade.
Unity 6.3 LTS (6000.3.18f1) + Photon PUN 2. Pixel art 32x32, câmera Pixel Perfect 960x540.
Build final: WebGL publicada no itch.io. Repositório: GitHub `Developerro/BrosXPlague`, branch `main`.

## Como trabalhar comigo

- Explicações em português. No código, nomes de variáveis, classes e identificadores sempre em inglês.
- Antes de implementar uma mecânica nova ou mudar uma regra do jogo: faça as perguntas de design primeiro, com opções e a sua sugestão marcada, e espere a resposta. Não decida regra de gameplay sozinho.
- Divida features grandes em passos pequenos e testáveis. No fim de cada passo, diga o que testar e o que mudar no Editor.
- Prefira corrigir e estender os scripts que já existem. Não crie script novo quando dá pra estender um existente, e não faça gambiarra.
- Se eu pedir algo que quebra uma regra já combinada (abaixo ou no código), avise antes de seguir.
- Pode rodar `git status` e `git diff` à vontade. Commit e push só quando eu pedir; nesse caso, sugira a mensagem.

## Convenções de código

- Comentários curtos, de uma linha, em português sem acento (ex.: `// So o host chama`). Nada de `/// <summary>` nem blocos de comentário.
- Namespaces seguem as pastas de `Assets/_Project/Scripts/`: `Plague.Core`, `Plague.Player`, `Plague.Patients`, `Plague.Gameplay`, `Plague.Networking`, `Plague.Interaction`, `Plague.UI`, `Plague.Utils`.
- Todo número ajustável fica no `GameConfig` (ScriptableObject em `Assets/_Project/Data/GameConfig.asset`). Nunca coloque número de gameplay fixo no código.
- Mudar o valor padrão de um campo no script não muda o asset já salvo, e campo renomeado perde o valor. Quando isso acontecer, me avise o que ajustar no Inspector.
- Singletons: `public static X Instance { get; private set; }`, com a checagem de duplicata no `Awake`.
- Referências do Inspector: `[SerializeField] private`.
- Enums compartilhados ficam em `Scripts/Core/GameEnums.cs`.

## Rede (PUN 2): regras que não podem quebrar

- O host (MasterClient) é a autoridade de tudo que é da partida: spawn, fila, diagnóstico, fuga, pontos, vidas, escolha de buff.
- Padrão de ação: o cliente pede com `RpcRequestX` para `RpcTarget.MasterClient`, o host valida e avisa todos com `RpcX` para `RpcTarget.All`.
- Pacientes são room objects (`PhotonNetwork.InstantiateRoomObject`) e só o host move eles. A posição sincroniza pelo `PhotonTransformView`.
- O que as duas máquinas precisam calcular igual (ex.: `Difficulty`) deriva de estado já sincronizado (ex.: `MatchScore`), sem RPC extra.
- Todo RPC novo ou com assinatura alterada exige **Refresh RPC List** no `PhotonServerSettings`. Sempre me lembre disso.
- Durante a loja o jogo pausa com `Time.timeScale = 0`; por isso o `ShopManager` ajusta `PhotonNetwork.MinimalTimeScaleToDispatchInFixedUpdate`.

## Mapa rápido dos scripts

- `Core/GameManager`, `Core/GameConfig`, `Core/GameEnums`: estado da partida, números do jogo, enums (`PatientState`, `BuffType`, etc.).
- `Patients/Patient`: o paciente inteiro (fila, exame, carroça, largar, devolver, entrega, fuga, tapa). Tem o registro `Patient.All` e `CountInState`.
- `Patients/PatientQueue`, `Patients/WaitingArea`, `Patients/QueueReturnZone`: fila (spawn e surto), área de espera, área de devolver.
- `Gameplay/DeliveryZone` (`ResolveArrival` pontua tanto carroça quanto fugitivo), `Gameplay/FleeRoute` (linhas de waypoints, só vizinhos).
- `Gameplay/MatchScore` (pontos, vidas, fim de jogo), `Gameplay/Difficulty` (sobe com a pontuação), `Gameplay/ShopManager` (escolha de buff roguelike: abre a cada `shopIntervalScore`, buff de graça por voto, empilha até o limite do `GameConfig`; `ShopManager.Stacks(buff)` e `IsActive(buff)`).
- `Player/PlayerInputReader` (WASD, E interage/larga, Espaço bate), `Player/PlayerMotor`, `Player/ExaminerAttack`, `Player/CartCargo` (lista de pacientes, lugares extras com o buff), `Player/CartVisual`, `Player/CartRunOver` (buff Carroça atropela).
- `UI/ExamQTE` (3 acertos, `BlocksInput`, `Cancel`), `UI/ScoreHUD`, `UI/GameOverUI`, `UI/ShopUI`, `UI/LobbyUI`.
- `Networking/ConnectionManager`, `Networking/PlayerRoleProperty`, `Networking/NetworkPlayerSpawner`, `Networking/PlayerNetworkController`.
- `Utils/DebugShortcuts`: Play direto na `02_Game` cria sala offline com os dois papéis (Tab troca). F1 entrega certa, F2 erro, F3 spawna, F4 surto, F5 abre escolha de buff, F6/F7 velocidade, F8 vidas infinitas, F12 painel. Só no Editor e em build de desenvolvimento.

## Unity

- Nunca leia nem edite `Library/`, `Temp/`, `Logs/`, `UserSettings/` e `Builds/`.
- Não edite `.unity`, `.prefab`, `.asset` nem `.meta` direto no texto sem eu pedir. Se for necessário, avise para eu fechar o Unity antes. Para mexer em cena e prefab, use as ferramentas do Unity MCP (se estiverem conectadas) ou me passe o passo a passo no Editor.
- Script novo: crie só o `.cs`. O Unity gera o `.meta` sozinho.
- Depois de editar scripts, confira se compilou (console do Unity via MCP, quando disponível).
- Teste de multiplayer: Editor principal como host e um clone do ParrelSync como cliente.
- Layers: Interactable (6), Player (7), Obstacle (8). Ordenação por altura: Transparency Sort Mode = Custom Axis (0, 1, 0).
- Obstáculos de cenário: prefabs em `Prefabs/Cenario/Complementos` (layer Obstacle, colisor só na base), colocados nos losangos livres das rotas de fuga, dentro de `Scenario/Objects`.
- A pasta `inputs/` na raiz (fora do git) é onde eu deixo conteúdo para importar; o que for usado vai para `Assets/_Project/Art/`.
- Cenas: `Assets/_Project/Scenes/01_Lobby` e `02_Game`. Prefabs de rede em `Assets/_Project/Resources/` (`Player`, `Patient`).

## Pendências conhecidas

- Paciente sentado na carroça usa `sortingOrder = -1` e aparece atrás das árvores. A correção planejada é tirar o -1 e deixar a ordenação por altura resolver.
- Pegar fugitivo correndo com a carroça: decisão pendente. Hoje o Carregador só pega fugitivo tonto (o buff Carroça atropela deixa ele tonto).
- Fila (8 lugares) e espera (6 lugares) na cena limitam as pilhas de Fila maior e Espera maior; para mais pilhas, adicionar pontos na cena.
- NPC7 e NPC8 ainda precisam de arte nova.
