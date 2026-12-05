# F1 23 Mod Launcher

Launcher independente para organizar mods de F1 23 no Windows, inspirado na experiência de gerenciamento de mods do Swofty. Nome provisório; sem vínculo com EA, Codemasters, Formula 1 ou Swofty.

## Estado atual

Base inicial em C# / WPF e .NET 10, sem dependências NuGet externas.

- Interface em português com seleção manual da pasta que contém `F1_23.exe`.
- Importação de ZIP com manifesto próprio, validação de caminhos e SHA-256.
- Biblioteca local com remoção de mods e seleção salva automaticamente ao marcar/desmarcar.
- Detecção de conflitos quando dois mods substituem o mesmo caminho, sem diferenciar maiúsculas.
- Prévia da aplicação, backups verificados e diário persistente antes de substituir arquivos.
- Aplicar e jogar por executável ou Steam, acompanhando `F1_23.exe` e restaurando após o encerramento.
- Restauração manual, recuperação após interrupções e bloqueio de alterações externas/backup corrompido.
- Instância única da interface e trava de operações de instalação.
- Testes com arquivos sintéticos, sem depender do jogo.

**Após selecionar uma pasta com `F1_23.exe`, você pode jogar com ou sem mods.** Sem nenhum mod marcado, o botão mostra **Jogar sem mods**: inicia o jogo sem criar backups ou alterar seus arquivos. Com mods selecionados, mostra **Aplicar e jogar**, verifica conflitos e apresenta os arquivos afetados antes de confirmar. Uma instalação pendente deve ser restaurada antes de iniciar sem mods. A importação isolada continua sem alterar o jogo. O fluxo de instalação foi testado com arquivos sintéticos; a inicialização real via Steam/EA ainda precisa de validação com uma cópia do F1 23.

## Executar

Requisito: Windows com SDK .NET 10 x64. Nesta máquina foi preparado um SDK isolado em `%LOCALAPPDATA%\F123Launcher\dotnet`, sem modificar o PATH. O script também aceita um SDK disponível no PATH.

```powershell
.\scripts\dev.ps1 build
.\scripts\dev.ps1 test
.\scripts\dev.ps1 run
```

Gerar um ZIP fictício para testar a importação na interface:

```powershell
.\scripts\New-DemoPackage.ps1
```

O pacote fica em `artifacts/example.demo.zip`. Não contém conteúdo do jogo nem representa um mod funcional.

## Aplicar, jogar e restaurar

1. Use **Localizar F1 23** e selecione a pasta que contém `F1_23.exe`.
   Para testar apenas a inicialização, deixe todos os mods desmarcados e clique em **Jogar sem mods**. Não é necessário importar nenhum pacote.
2. Importe um pacote no formato do launcher e marque seus mods. A seleção é salva automaticamente.
3. Escolha **Executável (Steam / EA)** para abrir o executável original e permitir o encaminhamento ao cliente, ou **Steam** para enviar a solicitação ao Steam (app 2108330). O cliente apropriado precisa estar instalado e sua cópia do jogo disponível.
4. Clique em **Aplicar e jogar** e confira a prévia. O launcher cria backups de todos os arquivos substituídos antes de modificar o primeiro destino.
5. Mantenha o launcher aberto. Ao detectar o encerramento de `F1_23.exe` por cinco segundos, ele restaura os originais e remove os arquivos novos da sessão.

Use mods em sessões offline. O launcher não desativa o multiplayer nem altera DRM, anticheat ou configurações de rede. O acompanhamento considera qualquer processo `F1_23`, bloqueando operações enquanto ele estiver aberto.

Se a inicialização não for detectada em 90 segundos, os mods permanecem aplicados para evitar restaurar enquanto o cliente ainda inicia o jogo. Cancele a inicialização pendente no Steam/EA e use **Restaurar originais** com o jogo fechado. Se o launcher for encerrado à força, a próxima abertura lê o diário: recupera operações interrompidas com o jogo fechado ou retoma o acompanhamento de uma sessão iniciada/solicitada.

Leia [os detalhes da recuperação](docs/installation.md) antes do primeiro teste no jogo.

## Remover mods

Use **Remover** na linha do mod e confirme. O launcher remove o conteúdo importado e retira o ID da seleção salva, preservando o ZIP de origem e os backups. Se houver uma instalação pendente, restaure os originais primeiro. Para adicionar novamente, importe o ZIP.

Se algum arquivo estiver bloqueado, o mod sai da biblioteca e os arquivos restantes ficam numa pasta oculta com prefixo `.removed-` dentro de `mods/`. A mensagem informa que a limpeza não foi concluída.

## Organização

```text
F123Launcher.slnx
src/
  F123Launcher.App/             Interface WPF e eventos da janela
  F123Launcher.Core/            Modelos, validação e planejamento de conflitos
  F123Launcher.Infrastructure/  Importação ZIP e persistência JSON
tests/
  F123Launcher.SmokeTests/       Verificações executáveis sem framework externo
scripts/                       Compilação, execução e pacote de demonstração
docs/                          Formato de pacote e próximas etapas
```

A interface depende de Infrastructure e Core; Core não depende da interface nem do disco. Dados de usuário ficam em `%LOCALAPPDATA%\F123Launcher\data`: `mods/`, `selection.json`, `settings.json`, `installation.json` e `backups/<id-da-operação>/`. Há uma única seleção do launcher, salva automaticamente; não há perfis na interface. Ela não isola saves. Em instalações antigas, a primeira seleção é recuperada do primeiro perfil, como na inicialização da versão anterior. O arquivo legado `profiles.json` permanece preservado.

## Limites desta base

O formato de ZIP é próprio: pacotes do Swofty e downloads arbitrários não são importados automaticamente. A verificação de conflitos compara arquivos inteiros, sem mesclar recursos internos de ERP. Uma seleção sem conflitos não garante compatibilidade no jogo. Não há descoberta automática Steam/EA, catálogo remoto, atualização de mods, hooks ou suporte a plugins executáveis. A restauração cobre apenas os arquivos do manifesto; não inclui saves, progresso ou arquivos produzidos pelo próprio jogo. Backups são mantidos sem limpeza automática e podem consumir espaço. Podem permanecer pastas vazias criadas para arquivos novos.

Leia [o formato dos pacotes](docs/mod-package.md) e [o plano de evolução](docs/roadmap.md).
