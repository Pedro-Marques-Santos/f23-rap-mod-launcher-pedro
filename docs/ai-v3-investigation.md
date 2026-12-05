# Investigação V3: defesa e cessão de posição

A V2 aprovada permanece intacta em artifacts/bahrain-ai-aggressive-v2-test.zip. Nenhum mod V3 foi aplicado ou empacotado nesta investigação.

## Evidência local no F1 23

Foi lido, sem modificar, game_package/gamedatabases/gamedatabases.bin: 426435 registros, 10950408 bytes, estrutura consumida integralmente. Os caminhos abaixo foram localizados por hash FNV-1a de 64 bits. A máscara de valores do F1 23, descrita no GvdbSandbox do EgoEngineLibrary, permitiu recuperar nomes de pilotos, números e curvas coerentes. O formato/máscara de valores do F1 25 não deve ser transplantado diretamente.

Valores encontrados no registro entrants.drivers.driver_0 (carlos_sainz-jr), também presentes no default_driver:

| Campo após ai_driver_config | Valor original |
|---|---|
| alongside.min_presence_within_buffer | curva constante 0.33 |
| overtake.braking_zone_abort_overtake_time | 0.6667 |
| overtake.close_range_car_lengths_to_continue_overtake | 2 |
| overtake.close_range_car_lengths_to_start_overtake | 1.5 |
| overtake.concede_slowdown_speed_diff | 1.75 |

Os campos existem e os valores foram confirmados no F1 23. A direção e o efeito exato de cada mudança ainda precisam de teste em jogo; os nomes e o mod equivalente do F1 25 são pistas, não prova de comportamento idêntico.

## Referências consultadas

- https://github.com/Kizikafuka/f1-25-ai-driver-behaviour — db/racecraft.json: altera os mesmos campos no F1 25.
- https://github.com/EgoEngineModding/Ego-Engine-Modding — src/Sandbox/GvdbSandbox.cs: máscara de valores de banco de gerações anteriores.
- https://github.com/Swofty-Developments/SwoftyLauncher — packages/formats/src/gvdb.rs e hash.rs: organização dos registros e hashes.

## Escopo antes do experimento

Esses registros são configurações de pilotos, não overrides por pista. Um pacote que altere o banco completo pode afetar outras pistas e modos, além de conflitar com mods de temporada/pilotos. Limitar a mudança ao Bahrein não foi demonstrado. Não presumir que o launcher saiba aplicar configurações de banco apenas enquanto estiver no Bahrein.

Candidato conservador para uma futura V3: testar primeiro apenas alongside.min_presence_within_buffer de 0.33 para 0.50, mantendo as demais curvas/parâmetros e todos os registros não relacionados exatamente iguais. A intenção é ceder espaço mais tarde; pode aumentar contatos. A implementação requer leitura/escrita com roundtrip integral, comparação registro a registro, backup/restauração e escopo global explicitamente aceito. Não aumentar o corredor lateral da V2 ao mesmo tempo, para isolar o efeito.

Os relatórios detalhados e nomes locais ficam em artifacts/ai-v3-investigation (ignorado pelo Git). Pneus, falhas, arquivos reais do jogo e a V2 não foram alterados.

## Experimento implementado
A V3 global foi autorizada posteriormente e gerada. Veja [configuracao, uso e validacao](ai-v3.md). A V2 permanece preservada.
