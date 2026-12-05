using System.Diagnostics;
using F123Launcher.Core;

namespace F123Launcher.Infrastructure;

public interface IGameRuntime
{
    bool IsRunning { get; }
    void Launch(string gameDirectory, GameLaunchMode mode);
    Task<bool> WaitForExitAsync(Action onStarted, CancellationToken cancellationToken = default);
}

public sealed class GameRuntime : IGameRuntime
{
    public bool IsRunning
    {
        get
        {
            var processes = Process.GetProcessesByName("F1_23");
            try { return processes.Length > 0; }
            finally { foreach (var process in processes) process.Dispose(); }
        }
    }

    public void Launch(string gameDirectory, GameLaunchMode mode)
    {
        var executable = SafeFiles.Resolve(gameDirectory, "F1_23.exe");
        var start = new ProcessStartInfo
        {
            FileName = mode switch
            {
                GameLaunchMode.Executable => executable,
                GameLaunchMode.Steam => "steam://rungameid/2108330",
                _ => throw new InvalidDataException("Modo de inicialização inválido.")
            },
            WorkingDirectory = gameDirectory,
            UseShellExecute = true
        };
        using var process = Process.Start(start);
    }

    public async Task<bool> WaitForExitAsync(Action onStarted, CancellationToken cancellationToken = default)
    {
        // Monitor the actual game, not Steam or the EA bootstrapper.
        var timeout = Stopwatch.StartNew();
        while (!IsRunning)
        {
            if (timeout.Elapsed >= TimeSpan.FromSeconds(90)) return false;
            await Task.Delay(500, cancellationToken);
        }
        onStarted();
        var absent = Stopwatch.StartNew();
        while (true)
        {
            if (IsRunning) absent.Restart();
            else if (absent.Elapsed >= TimeSpan.FromSeconds(5)) return true;
            await Task.Delay(500, cancellationToken);
        }
    }
}
