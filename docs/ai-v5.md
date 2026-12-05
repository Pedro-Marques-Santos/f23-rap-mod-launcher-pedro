# V5 global: referência baixa 0.10

Pacote local: `artifacts/global-ai-defense-v5-test.zip`.

Importe e ative **IA global V5 - referencia baixa 0.10 (teste)**. Desmarque V3 e V4; elas substituem o mesmo banco. A V2 do Bahrein pode continuar marcada junto com a V5.

Única mudança: curva `ai_driver_config.alongside.min_presence_within_buffer` constante 0.33 para constante 0.10 em 152 registros de pilotos. 0.10 e 0.1 são numericamente iguais. Esta variante global é o contraste baixo para comparar com V3 (0.50) e V4 (1.00). A hipótese é que a IA ceda espaço mais cedo; o efeito exato precisa ser confirmado no F1 23 em corrida. Não altera o corredor lateral de 35 cm da V2.

Validação: leitura integral de 426435 registros, roundtrip exato, somente 152 curvas alteradas, demais registros preservados. Importação, aplicação e restauração exata em cópia isolada aprovadas. Compatibilidade V2/V5 e conflitos V3/V5 e V4/V5 verificados. Hashes dos ZIPs V2/V3/V4 e do banco real foram conferidos antes/depois: inalterados. Pneus, falhas e demais configurações não foram alterados.

Relatório: `artifacts/global-ai-defense-v5-validation.json`. Gerador: `tools/AiV5Builder`; execute da raiz com .NET 10 e a pasta do F1 23 como argumento, como nas versões anteriores. Exige os pacotes locais V2/V3/V4 e as 152 curvas originais conhecidas em 0.33; recusa sobrescrever ZIP V5 existente.

Compare nas mesmas condições no Bahrein: mantenha a V2 ativa e alterne somente uma variante global por sessão, observando cessão de espaço lado a lado e contatos. Os arquivos do jogo precisam ser restaurados pelo launcher entre sessões.

O pacote contém o banco da instalação local e permanece ignorado pelo Git. Referências do formato e campo estão em `ai-v3-investigation.md` e `ai-v3.md`.
