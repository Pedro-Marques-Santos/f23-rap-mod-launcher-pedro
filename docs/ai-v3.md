# V3 global: cessão de espaço em 0.50

Pacote local: `artifacts/global-ai-defense-v3-test.zip`.

## Uso

Importe o ZIP e ative **IA global V3 - cede espaco mais tarde (teste)**. Esta V3 altera somente o banco global de pilotos; não inclui o ERP do Bahrein. Para manter também o corredor lateral e ataque/defesa aprovados no Bahrein, deixe a V2 marcada junto com a V3. O planejamento de arquivos foi validado sem conflitos entre esses dois pacotes. A V1 e o Improved AI completo devem continuar desmarcados nesse teste comparativo.

O ajuste global afeta todos os pilotos/configurações encontrados e todas as pistas que utilizem esses registros. Não é um ajuste exclusivo do Bahrein. Não combine com outro mod que substitua `game_package/gamedatabases/gamedatabases.bin` (por exemplo, temporadas ou pilotos) sem mesclagem própria.

## Alteração exata

Em 152 registros `entrants.drivers.driver_N`, a curva `ai_driver_config.alongside.min_presence_within_buffer` mudou de constante 0.33 para constante 0.50. A intenção é fazer a IA exigir maior presença do carro ao lado antes de ceder espaço. O efeito e sua direção no F1 23 precisam ser confirmados em corrida; valores maiores podem aumentar contatos.

Não foram alterados os parâmetros de início/continuidade de ultrapassagem, aborto de manobra, redução de velocidade ao ceder, dificuldade, ritmo, pneus ou falhas. A curva 0.50 não representa 50 cm de distância lateral.

## Validação realizada

- Leitura integral de 426435 registros e roundtrip sem edição exatamente igual ao arquivo de entrada.
- Edição com tamanho constante, sem alterar offsets, tipos, chaves ou contagem.
- Somente os 152 registros autorizados mudaram. Todos os outros valores foram comparados e preservados.
- Importação com hashes e aplicação/restauração exata em uma instalação fictícia.
- Compatibilidade do plano com o pacote V2 e verificação dos hashes da V2 e do banco real antes/depois: inalterados.

O relatório está em `artifacts/global-ai-defense-v3-validation.json`. A aparência/comportamento em jogo não faz parte dos testes automáticos. Use as mesmas condições da comparação anterior no Bahrein para avaliar defesa, cessões de espaço e contatos.

## Gerador

O código está em `tools/AiV3Builder`. Execute da raiz do repositório com .NET 10:

```powershell
dotnet run --project tools/AiV3Builder -- 'C:\Program Files (x86)\Steam\steamapps\common\F1 23'
```

Nesta máquina, o SDK também está em `%LOCALAPPDATA%\F123Launcher\dotnet\dotnet.exe`. O gerador exige o ZIP V2 local no caminho documentado e a configuração original conhecida de 152 curvas 0.33. Recusa curva inesperada, quantidade diferente ou ZIP V3 já existente. Não escreve no jogo; gera apenas os artefatos e usa pasta temporária isolada nos testes.

Referências de formato: [EgoEngineLibrary/GvdbSandbox](https://github.com/EgoEngineModding/Ego-Engine-Modding), [SwoftyLauncher GVDB](https://github.com/Swofty-Developments/SwoftyLauncher) e [AI Driver Behaviour](https://github.com/Kizikafuka/f1-25-ai-driver-behaviour). A máscara de valores é específica do F1 23. Nenhum binário de ferramenta externa é necessário ao gerador.

O ZIP contém o banco obtido da instalação local; permanece ignorado pelo Git. Recrie o pacote se o jogo ou outro mod atualizar o banco. O backup preserva o banco existente no início da sessão, não autentica que ele seja uma instalação limpa.
