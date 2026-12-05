# Investigação do executável: configuração de IA da V8

Somente leitura do executável e do processo F1_23 de PID 14740. Nenhum breakpoint, escrita de memória, pausa, injeção, alteração de arquivo do jogo ou mudança de valor foi realizado. Endereços abaixo são específicos desta execução/build e não devem ser reutilizados em outra versão/processo sem validação.

SHA-256 do executável: `3F802842A7DFFC82B90FAB7C02B009E812190F90D2EA01D4C8C57735E32A0966`.

## Rotinas identificadas no F1 23

O início da rotina em `0x14032EFB0` carrega campos `alongside.*` e chama o resolvedor de células em `0x14344C3B0`. O retorno é guardado na configuração. `alongside.min_presence_within_buffer` é resolvido no call em `0x14032F04C` e armazenado em `cfg+0x30` no endereço `0x14032F051`.

A rotina em `0x14032F3B0` resolve o grupo `overtake.*`. Ela é chamada em `0x14032F23C` com destino `cfg+0x1B8`. Relações confirmadas no código:

| Campo | Chamada ao resolvedor | Posição na configuração completa |
|---|---|---|
| braking_zone_abort_overtake_time | 0x14032F3DE | +0x1C0 |
| close_range_car_lengths_to_continue_overtake | 0x14032F3F4 | +0x1C8 |
| close_range_car_lengths_to_start_overtake | 0x14032F40A | +0x1D0 |
| concede_slowdown_speed_diff | 0x14032F541 (região conferida no disassembly) | +0x240 |

Dois callers diretos do parser completo foram encontrados: `0x1418AED70` e `0x1418C1B89`. O primeiro constrói explicitamente a chave de `default_driver` e `ai_driver_config` antes de chamar o parser. O segundo preenche uma configuração condicionalmente, no processamento de um perfil; a função completa e seu contexto de sessão ainda não foram totalmente reconstruídos.

O resolvedor retorna a célula P. A cadeia observada em memória é configuração → P → objeto do valor → float em objeto+8. Isso explica por que procurar apenas referências diretas ao objeto do valor encontrou somente a estrutura do banco. Para a curva, o objeto existe e contém 1.0, mas seu layout completo ainda é tratado como provisório.

Os nomes buscados inicialmente eram apenas as folhas. O código usa textos com prefixo, como `overtake.braking_zone_abort_overtake_time` e `alongside.min_presence_within_buffer`. Referências diretas a esses nomes completos foram encontradas.

## Ligação encontrada na memória

A busca por ponteiros para células encontrou 971 referências no limite de aproximadamente 8.46 GB/40 s de memória privada legível.

Foi identificado um bloco com passo de `0x460` e 22 posições de configuração candidatas, usando os offsets confirmados acima. Na posição inicial, os cinco campos estão sem associação. Nas posições 1 a 19 há os pilotos Ricciardo, Tsunoda, Gasly, Russell, Bottas, Albon, Magnussen, Hulkenberg, Verstappen, Sargeant, Norris, Perez, Sainz, Zhou, Hamilton, Stroll, Ocon, Alonso e Leclerc. As posições 20 e 21 usam default_driver.

Em cada uma das 21 posições associadas, os cinco ponteiros foram seguidos e a chave do registro correspondente ao piloto/campo foi validada. Os cinco valores correspondem à V8: 1.00 (curva candidata), 1.3334, 4, 3 e 3.5.

O padrão é compatível com uma configuração da sessão de 20 carros: uma posição sem IA, 19 nomes de pilotos e dois padrões. Isso é uma inferência forte de estrutura e seleção de sessão, não uma identificação final do objeto físico de cada carro ou uma captura de instruções executadas. Piastri não aparece entre os 19 nomes; não foi confirmado quem o usuário controla.

## O que foi e não foi demonstrado

Demonstrado: o código do F1 23 resolve os campos modificados e os coloca numa configuração; na sessão em andamento, o bloco candidato contém configurações por piloto ligadas às células modificadas da V8.

Ainda não demonstrado: que as rotinas de decisão de ultrapassagem da corrida leram esses campos num evento observado. Não foram capturados acessos da CPU. A existência do parser/configuração não prova influência em todas as modalidades, dificuldades, condições ou fases da disputa.

Também não é correto interpretar todos os valores maiores como maior agressividade. No código de referência do AI Driver Behaviour do F1 25, aumentar braking_zone_abort_overtake_time de 0.6667 para 0.9 faz parte do preset descrito como desistir antes da frenagem. Isso é um indício, não validação da mesma semântica no F1 23; a V8 pode combinar mudanças com efeitos opostos.

## Artefatos locais

- `artifacts/exe-ai-static-output.txt` e `artifacts/exe-ai-live-output.txt`.
- `artifacts/exe-ai-investigation/`: disassembly dos parsers e callers, endereços e hash do executável.
- `artifacts/memory-check/v8-driver-cell-xrefs.json`: referências às células.
- `artifacts/memory-check/v8-session-config-array.json`: posições e validação das cadeias de valores.
- Ferramentas de investigação em `.tools/`, sem modificar os geradores de mods.

Foram usadas somente leituras normais de processo. A comparação dos trechos carregados .tls/.xcode não alterou proteção ou código. Os endereços/estruturas do Swofty F1 25 serviram como pistas; os offsets acima foram obtidos e conferidos no F1 23. Disassembler: Iced, MIT, https://github.com/icedland/iced. Referência: https://github.com/Kizikafuka/f1-25-ai-driver-behaviour e https://github.com/Swofty-Developments/SwoftyLauncher.
