using F123Launcher.Core;

namespace F123Launcher.Infrastructure;

public sealed class GameSession(ModInstaller installer, IGameRuntime runtime)
{
    public async Task ApplyAndPlayAsync(string game, InstallPlan plan, GameLaunchMode mode,
        Action<string> report, CancellationToken cancellationToken = default)
    {
        if (plan.Mods.Count == 0)
        {
            await PlayWithoutModsAsync(game, mode, report, cancellationToken);
            return;
        }
        report("Verificando, criando backups e aplicando mods…");
        await Task.Run(() => installer.Apply(game, plan), cancellationToken);
        // Persist intent before contacting an external client. If it starts late, do not
        // restore automatically just because the game process hasn't appeared yet.
        installer.MarkLaunchRequested();
        report("Iniciando F1 23; aguardando o processo do jogo…");
        try { runtime.Launch(game, mode); }
        catch
        {
            if (!runtime.IsRunning) await Task.Run(installer.Restore, CancellationToken.None);
            throw;
        }
        await MonitorAndRestoreAsync(report, cancellationToken);
    }

    public async Task PlayWithoutModsAsync(string game, GameLaunchMode mode,
        Action<string> report, CancellationToken cancellationToken = default)
    {
        var directory = installer.ValidateUnmodifiedLaunch(game);
        report("Iniciando F1 23 sem aplicar mods…");
        runtime.Launch(directory, mode);
        var exited = await runtime.WaitForExitAsync(
            () => report("F1 23 em execução sem mods aplicados pelo launcher."), cancellationToken);
        if (!exited)
            throw new TimeoutException("F1_23.exe não foi detectado em 90 segundos. Confira o Steam/EA e o modo de inicialização. Nenhum mod foi aplicado.");
        report("Jogo encerrado. Nenhum mod foi aplicado pelo launcher.");
    }

    public async Task MonitorAndRestoreAsync(Action<string> report, CancellationToken cancellationToken = default)
    {
        var exited = await runtime.WaitForExitAsync(() =>
        {
            installer.MarkRunning();
            report("F1 23 em execução. Os originais serão restaurados ao sair.");
        }, cancellationToken);
        if (!exited)
            throw new TimeoutException("F1_23.exe não foi detectado em 90 segundos. Mods e backups foram mantidos. Cancele qualquer inicialização pendente no cliente e use Restaurar originais quando o jogo estiver fechado.");
        report("Jogo encerrado. Restaurando originais…");
        await Task.Run(installer.Restore, CancellationToken.None);
        report("Sessão encerrada. Arquivos originais restaurados.");
    }
}
