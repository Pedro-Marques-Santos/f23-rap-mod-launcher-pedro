# Próximas etapas

## 1. Instalação transacional e restauração — implementada

Disponível nesta versão:

- Validar raiz do jogo e impedir escrita enquanto `F1_23` estiver em execução.
- Recusar links simbólicos/junctions na cadeia de caminhos e conferir espaço em disco.
- Gerar prévia dos arquivos afetados e salvar originais com hashes por instalação/build.
- Persistir diário antes de cada alteração, com substituição atômica quando possível.
- Restaurar arquivos originais e remover apenas arquivos novos pertencentes à operação. Pastas vazias podem permanecer.
- Recuperar operação interrompida na próxima abertura e recusar sobrescrever alterações externas.
- Testar falha no meio da cópia, falta de espaço, jogo atualizado e backup danificado.

## 2. Sessões de jogo — base implementada

O botão Aplicar e jogar inicia por executável ou Steam e acompanha o processo real do jogo para restaurar ao sair. O ciclo foi validado com runtime simulado e interrupção real de processos de teste. Resta validar Steam/EA com uma instalação real e implementar descoberta automática. O modo EA usa o executável original; não há integração específica com a API do cliente. Saves e multiplayer não são isolados.

## 3. Experiência e distribuição

Instância única, bloqueio de operações simultâneas, remoção de mods e seleção única com salvamento automático foram adicionados. Migrar eventos para MVVM conforme a interface crescer; adicionar logs, atualização de mods, gerenciamento de espaço dos backups, empacotamento e assinatura. Catálogo online e atualizações automáticas ficam para depois da confiabilidade local.

## 4. Modding avançado

Investigar leitura/mesclagem de ERP e compatibilidade por versão. Hooks, menus internos e modelos de temporadas exigem pesquisa específica no F1 23; não são fornecidos pela estrutura atual.
