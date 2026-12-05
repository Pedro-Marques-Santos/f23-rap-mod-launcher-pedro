# V7 global: close_range_car_lengths_to_continue_overtake = 4

Pacote: `artifacts/global-ai-defense-v7-test.zip`.

Importe e ative **IA global V7 - continuidade de ultrapassagem 4 (teste)**. Para isolar a comparação, desmarque os outros mods de IA, incluindo V2/V3/V4/V5/V6 e Improved AI. A V2 continua salva, mas não está incorporada à V7. Os pacotes globais anteriores substituem o mesmo banco e não devem ser ativados junto com a V7.

Única alteração: `ai_driver_config.overtake.close_range_car_lengths_to_continue_overtake`, de 2 para 4 em 152 registros de pilotos. A base tem o mesmo SHA-256 original registrado antes da V3. O tempo de aborto na frenagem permanece em 0.6667, a curva de presença lado a lado em 0.33, e os demais registros permanecem originais, incluindo pneus e falhas.

O nome do campo sugere uma condição de continuidade da manobra expressa em comprimentos de carro, mas a interpretação exata e a direção do efeito no F1 23 ainda precisam de teste. O valor 4 não garante que a IA persista por mais tempo ou fique mais agressiva. Compare com o jogo original usando as mesmas condições.

Validação: 426435 registros lidos integralmente e roundtrip original exato; 152 valores alterados; chaves, tipos, tamanhos, offsets e todos os demais valores preservados. Importação, aplicação e restauração exata aprovadas em cópia isolada. Hashes do banco real e de todos os ZIPs anteriores foram conferidos antes/depois e permanecem iguais.

Relatório: `artifacts/global-ai-defense-v7-validation.json`. Gerador: `tools/AiV7Builder`. Execute da raiz com .NET 10 e a pasta do F1 23 como argumento. Exige o banco original conhecido e as 152 configurações em 2, recusando uma base diferente ou ZIP V7 já existente. A geração não aplica o mod no jogo.

O ZIP contém o banco da instalação local e permanece ignorado pelo Git. Referências do formato e dos campos estão em `ai-v3.md` e `ai-v3-investigation.md`.
