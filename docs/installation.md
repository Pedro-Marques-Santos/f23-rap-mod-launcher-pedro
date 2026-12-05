# Instalação e recuperação

## O que é salvo

`%LOCALAPPDATA%\F123Launcher\data\installation.json` registra a operação atual, a pasta absoluta do jogo, o SHA-256 de `F1_23.exe`, os destinos, os hashes originais e dos mods e quais escritas começaram/foram restauradas.

`backups/<id>/` guarda um `journal.json` de auditoria e arquivos numerados: `000000.original` é a cópia anterior do primeiro destino, se existia; `000000.mod` é o conteúdo preparado para ele. Não altere esses arquivos nem apague o diário durante uma instalação pendente. O estado `Restored` indica operação concluída; o próximo perfil recebe outro ID e não sobrescreve os backups antigos. Diretórios de preparação não publicados podem permanecer após falha de leitura/espaço, mas não representam alterações no jogo.

O original é o arquivo existente imediatamente antes da sessão, não uma cópia autenticada do Steam/EA. Se o jogo já estava modificado, o backup conserva essa versão. SHA-256 verifica integridade; não comprova autoria do mod.

## Ordem da operação

1. Recalcula conflitos e valida caminhos, hashes e espaço para backups, conteúdo preparado e cópia temporária. Recusa junctions, symlinks e reparse points nos caminhos do jogo, biblioteca e backups. A pasta de dados deve ficar separada da pasta do jogo.
2. Copia e verifica todos os conteúdos e originais sem alterar o jogo.
3. Grava o diário com flush em disco. Antes de escrever cada destino, persiste `WriteStarted`.
4. Copia para um arquivo temporário exclusivo na mesma pasta do destino, verifica o hash, confere que o destino ainda é o esperado e faz rename com substituição. Assim, uma interrupção da cópia não deixa um ERP parcialmente escrito no destino.
5. Registra `Applied` e, antes de pedir a inicialização ao cliente, `LaunchRequested`. Quando detecta o processo do jogo, registra `Running`.
6. Ao sair, pré-valida todos os destinos e backups e restaura cada arquivo. Arquivos novos são removidos somente se ainda corresponderem ao conteúdo aplicado. O diário chega a `Restored` após confirmar os resultados.

Falha na aplicação tenta rollback imediato. Se a restauração também falhar, o diário continua pendente e bloqueia outro perfil. Em uma interrupção durante a restauração, o processo pode retomar mesmo se o arquivo já foi restaurado e o último marcador ainda não foi salvo.

## Situações que bloqueiam a restauração

- Qualquer processo `F1_23` ainda está aberto.
- O executável mudou desde o backup, por exemplo após atualização do jogo.
- Um arquivo afetado não corresponde nem ao original nem ao conteúdo do mod.
- O backup original está ausente/corrompido ou um caminho foi transformado em link.
- Permissões, arquivos bloqueados, espaço insuficiente ou outra falha do sistema de arquivos.

O launcher mostra a causa e mantém os backups; não possui opção de forçar sobrescrita. Em caso de alteração externa, feche o jogo/cliente e preserve uma cópia do arquivo alterado fora da pasta do jogo. Corrija a causa indicada antes de repetir **Restaurar originais**. Atualizações do jogo exigem avaliar os arquivos e sua versão antes de qualquer recuperação manual: não substitua um executável novo só para contornar a checagem.

## Inicialização atrasada e fechamento do launcher

O Steam é acionado por `steam://rungameid/2108330`; o modo executável abre `F1_23.exe` pelo shell do Windows, sem argumentos extras ou alteração de proteções. O encaminhamento real ao EA/Steam depende da instalação e ainda precisa ser validado no jogo.

Se nenhum `F1_23` aparecer em 90 segundos, a operação fica pendente. Cancele qualquer início em andamento no cliente antes de confirmar a restauração manual. A recuperação automática também aguarda a inicialização quando o diário está em `LaunchRequested`.

A janela impede o fechamento normal durante aplicação, acompanhamento e restauração. Encerrar à força ou desligar o computador interrompe o acompanhamento; a próxima abertura pode recuperar pelo diário. Não é um serviço de fundo: se o launcher for encerrado, a restauração não ocorre até ser reaberto. O monitor espera cinco segundos sem o processo para tolerar reinicializações breves.

## Validação

`scripts/dev.ps1 test` executa testes com executável fictício e dados temporários. Cobre restauração normal, arquivos novos, aplicação parcial, rollback, restauração parcial, término abrupto real de processos de teste e recuperação numa nova instância, alteração externa, backup corrompido, executável atualizado, jogo aberto, falta de espaço, mod adulterado, conflitos e junctions. Symlinks são verificados se o Windows permitir criá-los; caso contrário esse caso é explicitamente ignorado. A sessão usa um runtime simulado, sem iniciar uma cópia real do F1 23.

Os testes não simulam falha física de disco/queda de energia. As verificações de caminho e processo se repetem nos pontos de escrita, mas não fornecem isolamento contra um programa externo que troque caminhos ou abra o jogo simultaneamente. Não atualize/verifique arquivos pelo cliente durante uma sessão modded.
