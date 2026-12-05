# Experimentos de IA no Bahrein

Estado aprovado pelo usuário: versão 2, experimental, gerada localmente a partir dos arquivos restaurados do F1 23.

- Arquivo de destino: `2023_asset_groups/environment_package/tracks/bahrain/wep/bahrain_common.erp`.
- `bahrain_common.trackmarkup`: ataque (`overtake`) e defesa (`block`) em `Pressure`, de `Start=0` a `End=0.9999` na `maintrack`. Os demais parâmetros dos overrides foram preservados.
- `bahrain_ai_track.aispline`: expansão de até 0,35 m dos limites laterais de corrida, com margem de 0,05 m em relação às linhas brancas e aos limites físicos. Limites já além dessas referências não foram expandidos. Foram alterados 560 limites laterais.
- Posições e normais dos gates, linha ideal, limites físicos e áreas de escape foram preservados. Pneus, falhas, eventos de travamento, física e recursos gráficos também foram preservados.

A expansão representa espaço disponível na pista, não distância entre carros nem um parâmetro confirmado de desistência. O usuário relatou melhora e aprovou essa configuração; isso não substitui uma comparação controlada em corrida.

A geração verificou os recursos internos do ERP e testou importação, aplicação e restauração em cópia isolada. Os arquivos reais do jogo não foram alterados durante a geração.

Os ZIPs, ERPs, relatórios binários e ferramentas baixadas permanecem locais, em `artifacts/` e `.tools/`, ignorados pelo Git. Não estão incluídos no repositório. A construção local utilizou [EgoEngineLibrary](https://github.com/EgoEngineModding/Ego-Engine-Modding), sob licença MIT. O código do launcher não depende dessa biblioteca.

Para usar o pacote local V2, desmarque a V1 e qualquer Improved AI que substitua o mesmo ERP. O launcher detecta o conflito se ambos estiverem selecionados.
