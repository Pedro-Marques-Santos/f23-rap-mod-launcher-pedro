# Austrália (Melbourne) — IA combativa V2 de teste

Pacote: `artifacts/melbourne-ai-aggressive-v2-test.zip`. Nome no launcher: **Australia - IA combativa V2 (teste)**.

Adapta o método aprovado no Bahrein: block/overtake em Pressure, um override de base 0..0.9999 da maintrack e expansão de até 0.35 m por lado dos racing limits, limitada a 0.05 m dentro da referência mais restritiva entre linhas brancas e limites físicos. Limites que já estavam além dessas referências não foram expandidos. Foram ampliados 558 limites laterais.

## Adaptação específica para Melbourne

Ao contrário do Bahrein, Melbourne tem oito overrides regionais, incluindo diferenças em yield_for_overtake_restrictions, steering_offset e throttle_fallibility. Um dos elementos também contém pit_ai_yield. Não foi feita uma simples remoção desses elementos.

Os oito elementos originais foram preservados com seus intervalos e atributos; somente block/overtake foram definidos como Pressure. O override de base foi adicionado antes deles, mantendo as restrições regionais de erros/direção e os atributos de cessão dos boxes. O efeito de precedência no jogo ainda precisa de teste, mas os flags e eventos originais foram conservados estruturalmente.

## Comparação com o Improved AI fornecido

Foi lido o pacote em `Área de Trabalho/games/Improved AI`, sem modificá-lo. Seu markup de Melbourne usa throttle_fallibility=Pressure, muda eventos de travamento para Both e chance_blowout de 0.05 para 1, além de substituir as regras regionais por um override global. Esses ajustes de erros/falhas não foram copiados.

Nosso pacote parte do ERP atual de Melbourne, preserva os eventos de pneus/travamentos e todos os demais recursos. A spline mantém posições e normais dos gates, linha ideal, áreas de escape e limites físicos/linhas brancas; apenas os racing limits descritos acima mudam.

## Uso e validação

Importe o ZIP, marque somente este pacote de pista e teste no GP da Austrália. Pode manter a V9 global para comparar o mesmo comportamento global com o corredor de Melbourne: seus arquivos de destino são diferentes. Não combine com Improved AI ou qualquer pacote que substitua melbourne_common.erp.

O pacote não inclui os parâmetros globais da V9 e não modifica o Bahrein. As versões anteriores foram conferidas por hash e permanecem preservadas.

Validação automática: somente dois fragmentos de recursos mudaram (trackmarkup e primeira parte da aispline). Os demais fragmentos foram comparados e preservados. Reversão das duas propriedades modificadas nos oito elementos e remoção do fallback reproduzem exatamente o XML original, preservando pneus, falhas e atributos mistos de boxes. XMLs relidos após salvar o ERP conferem. Importação, aplicação e restauração exata passaram em cópia isolada; o ERP real não foi alterado na geração.

Relatório: `artifacts/melbourne-ai-aggressive-v2-validation.json`; XMLs de comparação em `artifacts/melbourne-ai-analysis/`. Fonte local do gerador: `.tools/melbourne-ai-v2-builder/Program.cs`, também copiada para `artifacts/melbourne-ai-v2-builder-source.cs`. Usa EgoEngineLibrary (MIT), https://github.com/EgoEngineModding/Ego-Engine-Modding. ZIP/ERP permanecem locais e ignorados pelo Git.

O comportamento em corrida ainda precisa ser avaliado. Não representa maior velocidade ou um aumento confirmado da frequência de ataques.
