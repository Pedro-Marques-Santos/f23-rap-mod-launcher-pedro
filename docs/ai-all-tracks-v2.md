# Todas as pistas — IA combativa V2

Pacote dividido em partes independentes em `artifacts/all-tracks-ai-combative-v2/`, para respeitar o limite de 2 GiB descompactados por importação do launcher. A divisão considera até 1500 MiB de arquivos de pista por parte, deixando margem para o manifesto e a regravação dos ERPs.

## Uso

Encerre a sessão atual e aguarde a restauração pelo launcher. Importe cada ZIP de parte e marque todas as partes para habilitar os 26 circuitos. Também é possível ativar apenas a parte que contém a pista desejada; o manifesto descreve a lista de pistas.

Desmarque os pacotes individuais de Bahrein/Austrália e o Improved AI completo, pois substituem arquivos de pista iguais. A V9 global permanece separada e pode ser marcada junto com as partes: ela altera o banco global, não os ERPs de pista. Não combine variantes globais entre si.

## Configuração

- Ataque e defesa em Pressure na maintrack, com um override base de 0 a 0.9999 da volta.
- Overrides regionais originais mantidos em seus intervalos, alterando somente block/overtake. Outros atributos dos mesmos elementos, inclusive pit_ai_yield, são preservados.
- Override base usa as opções padrão de blue_flag, steering_offset, throttle_fallibility e yield_for_overtake_restrictions. As opções regionais originais continuam presentes.
- Racing limits ampliados em até 0.35 m por lado, com margem de 0.05 m dentro da referência mais restritiva entre linhas brancas e limites físicos. Limites já além dessas referências não são ampliados.
- Linha ideal, posições/normais dos gates, linhas brancas, limites físicos e áreas de escape preservados.
- Eventos de pneus, falhas e travamentos, física e recursos gráficos preservados da base de cada circuito.

A diferença para o Bahrein original da V2 é a preservação dos overrides regionais, conforme a adaptação de Melbourne. Não são copiados os ajustes de falhas/erros ou de normais do Improved AI.

## Originais e validação

Os arquivos reais do jogo não são modificados pelo gerador. Quando uma pista está aplicada numa sessão pendente, o gerador lê o backup anterior verificado pelo hash do diário; nos demais casos, lê o ERP existente. Rejeita uma base já marcada com o override combativo ou com override global Pressure conhecido. Isso não equivale a autenticar arquivos contra os manifestos da loja.

A comparação de XML reverte apenas as mudanças permitidas para confirmar que regras regionais e demais eventos permanecem iguais. O ERP reconstruído é comparado recurso por recurso e os XMLs são relidos. Cada parte é importada com verificação de hash; o plano de todas as partes é verificado sem conflitos e comparado com V9 separada. A aplicação e restauração são testadas em instalação fictícia, e os hashes dos arquivos reais e ZIPs anteriores são conferidos antes/depois.

O comportamento em corrida ainda precisa ser testado em cada circuito, especialmente em pistas estreitas como Mônaco. A intenção é favorecer disputas, sem garantir aumento de ataques ou ausência de contatos.

Relatório final: `artifacts/all-tracks-ai-combative-v2/validation.json`. Gerador local: `.tools/all-tracks-ai-v2-builder`, com EgoEngineLibrary (MIT), https://github.com/EgoEngineModding/Ego-Engine-Modding. Os pacotes contêm ERPs da instalação local e ficam fora do Git.

## Partes geradas

- part-1: abu_dhabi, austria, bahrain, baku, brazil, catalunya, hungaroring, imola, jeddah.
- part-2: las_vegas, losail, melbourne, mexico, miami, monaco, montreal, monza.
- part-3: paul_ricard, portimao, shanghai, silverstone, singapore, spa_francorchamps, suzuka, texas.
- part-4: zandvoort.

## Resultado final
Validação concluída: 26 circuitos em quatro partes importados, aplicados e restaurados exatamente numa instalação fictícia. Plano combinado com V9 sem conflitos. Arquivos reais de pista e pacotes anteriores preservados por hash. O comportamento em corrida não foi validado automaticamente nas 26 pistas.
