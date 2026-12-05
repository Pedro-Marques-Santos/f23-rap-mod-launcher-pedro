# V9 global — V8 com aborto na frenagem em 0.3333

Pacote: `artifacts/global-ai-defense-v9-test.zip`.

Importe e ative **IA global V9 - V8 com aborto 0.3333 (teste)**. Desmarque a V8 e as demais variantes globais, pois substituem o mesmo banco. Para comparar somente V8/V9, mantenha os outros mods de IA e de pista desmarcados nas duas sessões.

| Campo | V8 | V9 |
|---|---|---|
| alongside.min_presence_within_buffer | 1.00 | 1.00 |
| overtake.braking_zone_abort_overtake_time | 1.3334 | 0.3333 |
| overtake.close_range_car_lengths_to_continue_overtake | 4 | 4 |
| overtake.close_range_car_lengths_to_start_overtake | 3.0 | 3.0 |
| overtake.concede_slowdown_speed_diff | 3.50 | 3.50 |

A geração usou o banco do pacote V8, conferido contra seu manifesto. Somente o tempo de aborto foi alterado em 152 registros de pilotos. A V9 continua global e não inclui ERP de pista, corredor lateral, pneus ou falhas alterados. Todos os demais registros são exatamente os da V8.

Validação: leitura integral de 426435 registros, roundtrip original da V8 exato e comparação registro a registro: apenas 152 valores de braking_zone_abort_overtake_time mudaram. Tipos, chaves, tamanhos, offsets e todos os outros valores foram preservados. Importação, aplicação e restauração exata para a base V8 aprovadas em instalação fictícia. Hashes do banco real, fonte V8 e todos os ZIPs anteriores conferidos antes/depois: inalterados.

O tempo menor é uma hipótese para testar persistência na frenagem. O efeito no F1 23 ainda precisa de comparação em corrida nas mesmas condições; não é uma garantia de comportamento mais agressivo.

Relatório: `artifacts/global-ai-defense-v9-validation.json`. Gerador: `tools/AiV9Builder`. Execute da raiz do repositório com .NET 10 e a pasta do F1 23 como argumento. Exige a fonte V8 local conferida por hash e recusa sobrescrever o ZIP V9. Não aplica nem restaura nada na instalação real durante a geração.

Antes de trocar de V8 para V9, encerre a sessão e aguarde a restauração pelo launcher. Importe o novo ZIP, selecione só a variante desejada e inicie outra sessão. Não tente trocar o banco durante a corrida.

O ZIP inclui banco da instalação local e permanece ignorado pelo Git. As referências de formato/campos estão documentadas em `ai-v3.md` e `ai-v8-executable-investigation.md`.
