# V4 global: referência extrema 1.0

Pacote: `artifacts/global-ai-defense-v4-test.zip`. Valor de `ai_driver_config.alongside.min_presence_within_buffer`: constante 1.00 nos mesmos 152 registros de pilotos da V3. A escrita usa 1.00, numericamente igual a 1, para preservar o tamanho e os offsets do banco.

Importe e ative **IA global V4 - referencia extrema 1.0 (teste)**. Desmarque a V3, pois ambas substituem o banco global inteiro. A V2 do Bahrein pode continuar marcada junto com a V4; o planejamento foi verificado sem conflito entre esses dois arquivos.

Este é um teste de contraste, não um ajuste de defesa garantido. A hipótese é que a IA dê espaço mais tarde; a interpretação exata do valor 1.0 no F1 23 ainda precisa ser observada em corrida. Pode aumentar contatos e fechadas. Compare com V3 nas mesmas condições antes de escolher um valor definitivo. Não significa um metro de distância lateral nem um valor comprovado de sobreposição do carro.

Somente essa curva foi alterada. Pneus, falhas, física e demais registros permanecem iguais aos arquivos de entrada. V2 e V3 foram preservadas e verificadas por SHA-256 antes/depois. Os arquivos reais do jogo não foram alterados na geração.

Validação: 426435 registros lidos integralmente; roundtrip original exato; 152 registros alterados, demais registros preservados; importação e aplicação/restauração em cópia isolada aprovadas; conflito V3/V4 detectado; compatibilidade V2/V4 aprovada. Relatório em `artifacts/global-ai-defense-v4-validation.json`.

Gerador: `tools/AiV4Builder`, mesmo procedimento da V3, executado da raiz com .NET 10 e a pasta do jogo como argumento. Exige os ZIPs locais V2 e V3 para verificar preservação/compatibilidade, as 152 curvas originais conhecidas em 0.33 e recusa sobrescrever um ZIP V4 existente.

O pacote permanece local e ignorado pelo Git, pois contém o banco da instalação do usuário. Referências do formato e do parâmetro estão documentadas em `ai-v3.md` e `ai-v3-investigation.md`.
