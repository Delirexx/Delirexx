using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Security.Principal;
using System.Text;
using System.Windows;
using System.Windows.Input;
using Portimpex.StorageCare.Models;
using Portimpex.StorageCare.Services;

namespace Portimpex.StorageCare.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly LogService _log = new();
    private readonly PathSafetyService _pathSafety = new();
    private readonly StorageAnalyzer _analyzer;
    private readonly CleanupEngine _cleanup;
    private CancellationTokenSource? _cts;
    private DiskSummary _diskSummary = new();
    private string _logText = string.Empty;
    private double _progress;

    public ObservableCollection<AnalysisResult> Results { get; } = [];
    public ICommand AnalyzeCommand { get; }
    public ICommand CleanupCommand { get; }
    public ICommand ReportCommand { get; }
    public ICommand ExportLogCommand { get; }
    public ICommand CancelCommand { get; }
    public event PropertyChangedEventHandler? PropertyChanged;

    public DiskSummary DiskSummary { get => _diskSummary; set { _diskSummary = value; OnChanged(nameof(DiskSummary)); } }
    public string LogText { get => _logText; set { _logText = value; OnChanged(nameof(LogText)); } }
    public double Progress { get => _progress; set { _progress = value; OnChanged(nameof(Progress)); } }
    public string ElevationMessage => IsElevated() ? "Executando como administrador." : "Algumas áreas do sistema exigem permissão de administrador para análise e limpeza completas.";

    public MainViewModel()
    {
        _analyzer = new StorageAnalyzer(_pathSafety, _log);
        _cleanup = new CleanupEngine(_pathSafety, _log);
        _log.MessageLogged += line => Application.Current.Dispatcher.Invoke(() => LogText += line + Environment.NewLine);
        AnalyzeCommand = new RelayCommand(async _ => await AnalyzeAsync());
        CleanupCommand = new RelayCommand(async _ => await CleanupAsync());
        ReportCommand = new RelayCommand(_ => GenerateReport());
        ExportLogCommand = new RelayCommand(_ => ExportLog());
        CancelCommand = new RelayCommand(_ => _cts?.Cancel());
        DiskSummary = _analyzer.GetDiskSummary();
        _log.Info("Aplicativo iniciado. Arquivos do OneDrive são protegidos e nunca serão modificados.");
    }

    private async Task AnalyzeAsync()
    {
        _cts = new CancellationTokenSource();
        Progress = 0;
        Results.Clear();
        try
        {
            DiskSummary = _analyzer.GetDiskSummary();
            var results = await _analyzer.AnalyzeAsync(new Progress<double>(p => Progress = p), _cts.Token);
            foreach (var item in results) Results.Add(item);
            _log.Info($"Análise concluída com {Results.Count} resultados.");
        }
        catch (OperationCanceledException) { _log.Warning("Operação cancelada pelo usuário."); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException) { _log.Error($"Falha durante análise: {ex.Message}"); }
    }

    private async Task CleanupAsync()
    {
        var selected = Results.Where(r => r.Selected && r.CanCleanAutomatically && r.RiskLevel == RiskLevel.Seguro).ToList();
        var ignored = Results.Count(r => r.Selected && (!r.CanCleanAutomatically || r.RiskLevel != RiskLevel.Seguro));
        var estimate = selected.Sum(r => r.SizeBytes);
        var files = selected.Sum(r => r.FileCount);
        var message = $"Pré-visualização da limpeza segura:\n\nCategorias selecionadas: {string.Join(", ", selected.Select(s => s.Subcategory).Distinct())}\nEspaço estimado a liberar: {Utilities.FileSizeFormatter.Format(estimate)}\nQuantidade de arquivos: {files}\nItens ignorados por segurança: {ignored}\n\nArquivos do OneDrive são protegidos e nunca serão modificados.\nDocumentos e dados corporativos não serão apagados.\n\nDeseja continuar?";
        if (selected.Count == 0 || MessageBox.Show(message, "Confirmar limpeza segura", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        _cts = new CancellationTokenSource();
        try
        {
            var summary = await _cleanup.CleanAsync(selected, new Progress<double>(p => Progress = p), _cts.Token);
            MessageBox.Show($"Limpeza concluída. Liberado: {Utilities.FileSizeFormatter.Format(summary.BytesFreed)}. Arquivos removidos: {summary.RemovedFiles}. Ignorados: {summary.IgnoredItems}.", "Portimpex Storage Care", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (OperationCanceledException) { _log.Warning("Limpeza cancelada pelo usuário."); }
    }

    private void GenerateReport()
    {
        var report = new ReportGenerator().Generate(Results, DiskSummary, new SystemInfoProvider(_log).Get());
        _log.Info($"Relatório gerado: {report.HtmlPath} e {report.TextPath}");
        MessageBox.Show($"Relatórios gerados:\n{report.HtmlPath}\n{report.TextPath}", "Relatório", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ExportLog()
    {
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var path = _log.Export(string.IsNullOrWhiteSpace(desktop) ? _log.LogDirectory : desktop);
        MessageBox.Show($"Log exportado para:\n{path}", "Exportar log", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private static bool IsElevated()
    {
        if (!OperatingSystem.IsWindows()) return false;
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    private void OnChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private sealed class RelayCommand : ICommand
    {
        private readonly Func<object?, Task>? _async;
        private readonly Action<object?>? _sync;
        public RelayCommand(Func<object?, Task> async) => _async = async;
        public RelayCommand(Action<object?> sync) => _sync = sync;
        public bool CanExecute(object? parameter) => true;
        public async void Execute(object? parameter) { if (_async is not null) await _async(parameter); else _sync?.Invoke(parameter); }
        public event EventHandler? CanExecuteChanged;
    }
}
