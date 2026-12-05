# V8 global — cinco parâmetros altos experimentais

Pacote: `artifacts/global-ai-defense-v8-test.zip`.

| Campo após ai_driver_config | Original | V8 |
|---|---|---|
| alongside.min_presence_within_buffer | curva constante 0.33 | curva constante 1.00 |
| overtake.braking_zone_abort_overtake_time | 0.6667 | 1.3334 |
| overtake.close_range_car_lengths_to_continue_overtake | 2 | 4 |
| overtake.close_range_car_lengths_to_start_overtake | 1.5 | 3.0 |
| overtake.concede_slowdown_speed_diff | 1.75 | 3.50 |

Valores numéricos altos para contraste. Não são limites máximos confirmados do motor e não garantem aumento de agressividade. A direção do efeito de cada campo e das interações precisa ser observada em corrida. Como cinco variáveis mudam juntas, este pacote não isola a contribuição de cada uma.

Importe e ative somente **IA global V8 - cinco parametros extremos (teste)**. Desmarque V2 a V7, Improved AI e outros mods de IA para avaliar apenas os parâmetros globais. A V8 não altera nenhum arquivo de pista, nem inclui o corredor lateral do Bahrein. Aplica-se globalmente aos 152 registros de pilotos identificados.

Gerado de um backup original cujo SHA-256 confere com a base anterior à V3. A instalação atual do jogo estava com outro banco e não foi alterada para gerar este pacote. Todos os parâmetros não listados, pneus, falhas, física e recursos de pista foram preservados da base original.

Validações: 426435 registros lidos integralmente, roundtrip original exato, somente 760 valores alterados (cinco por registro de piloto), mesma estrutura e todos os demais valores preservados. Importação, aplicação e restauração em cópia isolada aprovadas. Hashes do banco real e de todos os ZIPs anteriores conferidos antes/depois: inalterados.

Relatório: `artifacts/global-ai-defense-v8-validation.json`. Gerador: `tools/AiV8Builder`, .NET 10, executado da raiz com dois argumentos: pasta do jogo e arquivo de backup original conhecido. Recusa base diferente ou ZIP V8 já existente.

Restaure a sessão atual pelo launcher antes de iniciar o teste V8. O ZIP contém banco da instalação local, permanece ignorado pelo Git e não deve ser redistribuído. Referências do formato/campos estão em `ai-v3-investigation.md` e `ai-v3.md`.
