using System.IO;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using F123Launcher.Core;
using F123Launcher.Infrastructure;
using Microsoft.Win32;

namespace F123Launcher.App;

public partial class MainWindow : Window
{
    private readonly LauncherStore store = new();
    private readonly IGameRuntime runtime = new GameRuntime();
    private readonly ModInstaller installer;
    private bool busy;
    private bool initialized;
    private List<ModProfile> profiles = [];
    private List<InstalledMod> library = [];
    private List<ModRow> rows = [];
    public MainWindow()
    {
        installer = new ModInstaller(store, runtime);
        InitializeComponent();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        SetBusy(true);
        try
        {
            var settings = store.LoadSettings();
            GamePath.Text = settings.GameDirectory ?? "Nenhuma pasta selecionada";
            LaunchMode.SelectedIndex = settings.LaunchMode == GameLaunchMode.Steam ? 1 : 0;
            profiles = store.LoadProfiles();
            Profiles.ItemsSource = profiles;
            Profiles.SelectedIndex = profiles.Count > 0 ? 0 : -1;
            ReloadLibrary();
            initialized = true;
            var pending = installer.GetPending();
            if (pending is null) Status.Text = "Pronto. Localize o jogo para jogar com ou sem mods.";
            else if (runtime.IsRunning || pending.State == InstallationState.LaunchRequested)
            {
                Status.Text = "Retomando o acompanhamento da sessão pendente…";
                await new GameSession(installer, runtime).MonitorAndRestoreAsync(Report);
            }
            else
            {
                Status.Text = "Recuperando instalação interrompida…";
                await Task.Run(installer.Restore);
                Status.Text = "Recuperação concluída. Arquivos originais restaurados.";
            }
        }
        catch (Exception ex) { ShowError(ex); }
        finally { SetBusy(false); RefreshActions(); }
    }

    private void LocateGame(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var dialog = new OpenFolderDialog { Title = "Selecione a pasta que contém F1_23.exe" };
        if (dialog.ShowDialog() != true) return;
        if (!File.Exists(Path.Combine(dialog.FolderName, "F1_23.exe")))
            throw new InvalidDataException("F1_23.exe não foi encontrado nesta pasta.");
        if (installer.GetPending() is not null) throw new InvalidOperationException("Restaure a instalação pendente antes de trocar de pasta.");
        store.SaveSettings(new LauncherSettings(dialog.FolderName, SelectedLaunchMode));
        GamePath.Text = dialog.FolderName;
        Status.Text = "Pasta salva. Nenhum arquivo do jogo foi alterado.";
        RefreshActions();
    });

    private async void ImportMod(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Pacote de mod (*.zip)|*.zip" };
        if (dialog.ShowDialog() != true) return;
        SetBusy(true);
        Status.Text = "Importando e verificando SHA-256…";
        try
        {
            var imported = await Task.Run(() => new ModImporter(store).Import(dialog.FileName));
            ReloadLibrary();
            Status.Text = $"{imported.Manifest.Name} importado para a biblioteca.";
        }
        catch (Exception ex) { ShowError(ex); }
        finally { SetBusy(false); RefreshActions(); }
    }

    private void ReloadLibrary()
    {
        library = store.LoadLibrary();
        LoadSelection();
        EmptyState.Visibility = library.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ProfileChanged(object sender, SelectionChangedEventArgs e) => LoadSelection();
    private void LoadSelection()
    {
        var active = Profiles.SelectedItem as ModProfile;
        rows = library.Select(m => new ModRow(m.Manifest,
            active?.ModIds.Contains(m.Manifest.Id, StringComparer.OrdinalIgnoreCase) == true, RefreshActions)).ToList();
        ModsList.ItemsSource = rows;
        RefreshActions();
    }

    private void CreateProfile(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var name = NewProfileName.Text.Trim();
        if (name.Length is < 1 or > 80 || profiles.Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("Informe um nome único de até 80 caracteres.");
        var profile = new ModProfile(name, []);
        var updated = profiles.Append(profile).ToList();
        store.SaveProfiles(updated);
        profiles = updated;
        Profiles.ItemsSource = profiles;
        Profiles.SelectedItem = profile;
        NewProfileName.Clear();
    });

    private ModProfile CurrentSelection() => new(
        (Profiles.SelectedItem as ModProfile)?.Name ?? throw new InvalidOperationException("Selecione um perfil."),
        rows.Where(r => r.Enabled).Select(r => r.Id).ToList());

    private void SaveProfile(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var selected = CurrentSelection();
        var updated = profiles.Select(p => p.Name == selected.Name ? selected : p).ToList();
        store.SaveProfiles(updated);
        profiles = updated;
        Profiles.ItemsSource = profiles;
        Profiles.SelectedItem = selected;
        Status.Text = "Perfil salvo.";
    });

    private void CheckConflicts(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var plan = InstallPlanner.Create(library, CurrentSelection());
        var message = plan.Mods.Count == 0 ? "Nenhum mod selecionado. Você pode iniciar o jogo com Jogar sem mods."
            : plan.Conflicts.Count == 0 ? $"{plan.Mods.Count} mod(s): nenhum conflito de arquivos. Compatibilidade em jogo ainda precisa ser testada."
            : string.Join(Environment.NewLine, plan.Conflicts.Select(c => $"{c.Target}: {string.Join(", ", c.ModIds)}"));
        MessageBox.Show(this, message, "Verificação do perfil");
        Status.Text = "Verificação concluída. O jogo não foi alterado.";
    });

    private GameLaunchMode SelectedLaunchMode => LaunchMode.SelectedIndex == 1 ? GameLaunchMode.Steam : GameLaunchMode.Executable;

    private void LaunchModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!initialized) return;
        Guard(() => store.SaveSettings(store.LoadSettings() with { LaunchMode = SelectedLaunchMode }));
    }

    private async void ApplyAndPlay(object sender, RoutedEventArgs e)
    {
        SetBusy(true);
        try
        {
            var game = store.LoadSettings().GameDirectory ?? throw new InvalidOperationException("Localize o F1 23 primeiro.");
            var plan = InstallPlanner.Create(library, CurrentSelection());
            if (plan.Mods.Count == 0)
            {
                await new GameSession(installer, runtime).ApplyAndPlayAsync(game, plan, SelectedLaunchMode, Report);
                return;
            }
            Status.Text = "Verificando arquivos e espaço em disco…";
            var preview = await Task.Run(() => installer.Preview(game, plan));
            var targets = plan.Mods.SelectMany(m => m.Manifest.Files).Select(f => f.Target).ToList();
            var list = string.Join(Environment.NewLine, targets.Take(12));
            if (targets.Count > 12) list += $"{Environment.NewLine}… e mais {targets.Count - 12} arquivo(s).";
            var summary = $"Pasta: {game}{Environment.NewLine}{Environment.NewLine}"
                + $"{preview.FileCount} arquivo(s): {preview.ExistingFiles} substituição(ões) com backup e {preview.FileCount - preview.ExistingFiles} novo(s)."
                + $"{Environment.NewLine}{Environment.NewLine}{list}{Environment.NewLine}{Environment.NewLine}"
                + "Os originais serão restaurados após o jogo encerrar. Aplicar e iniciar?";
            if (MessageBox.Show(this, summary, "Aplicar perfil", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                Status.Text = "Aplicação cancelada. Nenhum arquivo foi alterado.";
                return;
            }
            await new GameSession(installer, runtime).ApplyAndPlayAsync(game, plan, SelectedLaunchMode, Report);
        }
        catch (Exception ex) { ShowError(ex); }
        finally { SetBusy(false); RefreshActions(); }
    }

    private async void RestoreOriginals(object sender, RoutedEventArgs e)
    {
        SetBusy(true);
        try
        {
            var pending = installer.GetPending();
            if (pending?.State == InstallationState.LaunchRequested
                && MessageBox.Show(this, "Cancele qualquer inicialização pendente no Steam/EA antes de restaurar. O jogo e a solicitação de inicialização estão encerrados?",
                    "Inicialização pendente", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            Status.Text = "Verificando backups e restaurando originais…";
            await Task.Run(installer.Restore);
            Status.Text = "Arquivos originais restaurados. Backups preservados.";
        }
        catch (Exception ex) { ShowError(ex); }
        finally { SetBusy(false); RefreshActions(); }
    }

    private void SetBusy(bool value)
    {
        busy = value;
        IsEnabled = !value;
    }

    private void RefreshActions()
    {
        try
        {
            ApplyButton.Content = rows.Any(row => row.Enabled) ? "Aplicar e jogar" : "Jogar sem mods";
            var pending = installer.GetPending();
            RestoreButton.IsEnabled = !busy && pending is not null;
            ApplyButton.IsEnabled = !busy && initialized && pending is null && store.LoadSettings().GameDirectory is not null;
        }
        catch (Exception ex)
        {
            ApplyButton.IsEnabled = false;
            RestoreButton.IsEnabled = false;
            ShowError(ex);
        }
    }

    private void Report(string message) => Dispatcher.Invoke(() => Status.Text = message);

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!busy) return;
        e.Cancel = true;
        MessageBox.Show(this, "Aguarde a operação terminar. Durante uma sessão, encerre o F1 23 para permitir a restauração antes de fechar o launcher.", "Operação em andamento");
    }

    private void Guard(Action action)
    {
        try { action(); }
        catch (Exception ex) { ShowError(ex); }
    }
    private void ShowError(Exception ex)
    {
        Status.Text = ex.Message;
        var details = ex is AggregateException aggregate
            ? ex.Message + Environment.NewLine + string.Join(Environment.NewLine, aggregate.Flatten().InnerExceptions.Select(error => error.Message))
            : ex.Message;
        MessageBox.Show(this, details, "F1 23 Launcher", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}

public sealed class ModRow(ModManifest manifest, bool enabled, Action selectionChanged)
{
    public string Id => manifest.Id;
    public string Name => manifest.Name;
    public string Details => $"{manifest.Author} · v{manifest.Version} · {manifest.Files.Count} arquivo(s)";
    private bool enabled = enabled;
    public bool Enabled
    {
        get => enabled;
        set
        {
            if (enabled == value) return;
            enabled = value;
            selectionChanged();
        }
    }
}
