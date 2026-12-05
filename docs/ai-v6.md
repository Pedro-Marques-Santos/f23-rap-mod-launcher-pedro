# V6 global: braking_zone_abort_overtake_time = 1.3334

Pacote: `artifacts/global-ai-defense-v6-test.zip`.

Importe e ative **IA global V6 - aborto na frenagem 1.3334 (teste)**. Para avaliar somente esse parâmetro, desmarque todos os outros mods de IA, incluindo V2, V3, V4, V5 e Improved AI. A V2 permanece salva, mas não é incorporada à V6. V3/V4/V5 também substituem o banco global e não podem ser combinadas com V6 sem mesclagem.

Única alteração: `ai_driver_config.overtake.braking_zone_abort_overtake_time`, de 0.6667 para 1.3334 nos 152 registros conhecidos de pilotos. O banco foi gerado a partir do SHA-256 original registrado antes da V3, e não de uma variante anterior. `min_presence_within_buffer` permanece em 0.33; início/continuidade de ataque, redução de velocidade ao ceder, pneus, falhas e todos os demais registros permanecem originais.

O efeito exato desse campo no F1 23 ainda não está confirmado. A hipótese é alterar o momento de abortar uma ultrapassagem na frenagem. Dobrar o valor não comprova dobrar o tempo de disputa, nem garante mais agressividade. Compare em condições iguais, alterando somente a variante global entre sessões.

Validação realizada: 426435 registros lidos integralmente; roundtrip original exato; 152 valores de tipo float alterados; tipos, chaves, tamanhos, offsets e demais valores preservados. Importação, instalação e restauração exata aprovadas em cópia isolada. Banco real e ZIPs anteriores tiveram hashes conferidos antes/depois e não foram alterados. Detalhes em `artifacts/global-ai-defense-v6-validation.json`.

Gerador: `tools/AiV6Builder`. Execute da raiz do repositório com .NET 10, passando a pasta do F1 23. Exige a referência local da V3 e o banco original conhecido; recusa uma base diferente, valores inesperados ou ZIP V6 já existente. A produção do pacote não aplica o mod no jogo.

O ZIP contém o banco da instalação local e permanece ignorado pelo Git. Referências do formato e dos parâmetros estão em `ai-v3-investigation.md` e `ai-v3.md`.
