using Portimpex.StorageCare.Models;

namespace Portimpex.StorageCare.Services;

public sealed class StorageAnalyzer
{
    private readonly PathSafetyService _pathSafety;
    private readonly LogService _log;
    private readonly DellArtifactDetector _dell;
    private readonly SafeFileEnumerator _enumerator;
    private readonly BrowserCacheAnalyzer _browser;

    public StorageAnalyzer(PathSafetyService pathSafety, LogService log)
    {
        _pathSafety = pathSafety;
        _log = log;
        _dell = new DellArtifactDetector();
        _enumerator = new SafeFileEnumerator(pathSafety, log);
        _browser = new BrowserCacheAnalyzer();
    }

    public Task<List<AnalysisResult>> AnalyzeAsync(IProgress<double>? progress, CancellationToken token) => Task.Run(() =>
    {
        _log.Info("Início da análise de armazenamento.");
        var results = new List<AnalysisResult>();
        AddDiskSummary(results);
        var targets = new (string Path, CleanupCategory Category, string Subcategory, RiskLevel Risk, bool CanClean, string Reason)[]
        {
            (Path.GetTempPath(), CleanupCategory.Temporarios, "%TEMP%", RiskLevel.Seguro, true, "Temporários do usuário com preferência para arquivos antigos."),
            (@"C:\Windows\Temp", CleanupCategory.Temporarios, "Windows Temp", RiskLevel.Seguro, true, "Temporários do Windows."),
            (@"C:\Windows\SoftwareDistribution\Download", CleanupCategory.WindowsUpdate, "Windows Update Download", RiskLevel.Seguro, true, "Cache de download do Windows Update."),
            (@"C:\ProgramData\Microsoft\Windows\DeliveryOptimization", CleanupCategory.DeliveryOptimization, "Delivery Optimization", RiskLevel.Seguro, true, "Cache de otimização de entrega."),
            (@"C:\ProgramData\Microsoft\Windows\WER", CleanupCategory.WindowsErrorReporting, "Windows Error Reporting", RiskLevel.Seguro, true, "Relatórios de erro antigos do Windows."),
            (@"C:\Windows\Logs", CleanupCategory.Logs, "Windows Logs", RiskLevel.Revisar, false, "Logs do Windows para revisão."),
            (@"C:\Windows\System32\LogFiles", CleanupCategory.Logs, "System32 LogFiles", RiskLevel.Revisar, false, "Logs do sistema para revisão.")
        };
        var step = 0;
        foreach (var target in targets)
        {
            token.ThrowIfCancellationRequested();
            progress?.Report(++step * 50.0 / Math.Max(1, targets.Length));
            results.Add(AnalyzeDirectory(target.Path, target.Category, target.Subcategory, target.Risk, target.CanClean, target.Reason, token));
        }
        results.Add(new RecycleBinService().Analyze());
        foreach (var r in _browser.Analyze(_enumerator, token)) results.Add(r);
        AnalyzeDell(results, token);
        AddLargeFiles(results, token);
        AddOneDriveAggregate(results);
        progress?.Report(100);
        _log.Info("Fim da análise de armazenamento.");
        return results.OrderByDescending(r => r.SizeBytes).ToList();
    }, token);

    public DiskSummary GetDiskSummary()
    {
        try
        {
            var drive = new DriveInfo("C");
            return new DiskSummary { TotalBytes = drive.TotalSize, FreeBytes = drive.AvailableFreeSpace };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Warning($"Não foi possível obter resumo do disco C:: {ex.Message}");
            return new DiskSummary();
        }
    }

    private void AddDiskSummary(List<AnalysisResult> results)
    {
        var disk = GetDiskSummary();
        results.Add(new AnalysisResult { Category = CleanupCategory.SistemaProtegido, Subcategory = "Disco C:", Path = @"C:\", SizeBytes = disk.UsedBytes, FileCount = 0, RiskLevel = RiskLevel.Protegido, CanCleanAutomatically = false, ClassificationReason = "Resumo agregado do disco; diretório raiz nunca é limpo." });
    }

    private AnalysisResult AnalyzeDirectory(string path, CleanupCategory category, string subcategory, RiskLevel risk, bool canClean, string reason, CancellationToken token)
    {
        _log.Info($"Analisando diretório: {path}");
        var files = _enumerator.EnumerateFiles(path, token).Where(f => IsOldSafeCandidate(f, category)).Take(200000).ToList();
        return new AnalysisResult { Category = category, Subcategory = subcategory, Path = path, SizeBytes = files.Sum(SafeLength), FileCount = files.Count, MostRecentFile = files.Count == 0 ? null : files.Max(f => new DateTimeOffset(f.LastWriteTime)), AverageAgeDays = files.Count == 0 ? null : files.Average(f => (DateTimeOffset.Now - f.LastWriteTime).TotalDays), RiskLevel = _pathSafety.IsProtectedPath(path) ? RiskLevel.Protegido : risk, CanCleanAutomatically = canClean && _pathSafety.CanDelete(path, category), Selected = canClean && _pathSafety.CanDelete(path, category), ClassificationReason = _pathSafety.IsProtectedPath(path) ? _pathSafety.GetProtectionReason(path) : reason };
    }

    private void AnalyzeDell(List<AnalysisResult> results, CancellationToken token)
    {
        foreach (var root in _dell.SuspiciousRoots().Where(Directory.Exists))
        {
            var files = _enumerator.EnumerateFiles(root, token).Take(200000).ToList();
            var newest = files.Count == 0 ? null : files.Max(f => new DateTimeOffset(f.LastWriteTime));
            results.Add(_dell.Classify(root, files.Sum(SafeLength), files.Count, newest));
        }
    }

    private void AddLargeFiles(List<AnalysisResult> results, CancellationToken token)
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var scanRoots = new[] { Path.Combine(profile, "Downloads"), Path.GetTempPath() };
        foreach (var root in scanRoots.Where(Directory.Exists))
        {
            foreach (var file in _enumerator.EnumerateFiles(root, token).Where(f => SafeLength(f) >= 500L * 1024 * 1024).Take(100))
            {
                results.Add(new AnalysisResult { Category = root.EndsWith("Downloads", StringComparison.OrdinalIgnoreCase) ? CleanupCategory.DownloadsRevisar : CleanupCategory.ArquivoGrande, Subcategory = "Arquivo grande acima de 500 MB", Path = file.FullName, SizeBytes = SafeLength(file), FileCount = 1, MostRecentFile = new DateTimeOffset(file.LastWriteTime), RiskLevel = RiskLevel.Revisar, CanCleanAutomatically = false, ClassificationReason = "Arquivo grande listado somente para análise/revisão, sem limpeza automática." });
            }
        }
    }

    private void AddOneDriveAggregate(List<AnalysisResult> results)
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var candidates = Directory.Exists(profile) ? Directory.GetDirectories(profile, "OneDrive*") : Array.Empty<string>();
        if (candidates.Length > 0 || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OneDrive")))
        {
            results.Add(new AnalysisResult { Category = CleanupCategory.OneDriveProtegido, Subcategory = "OneDrive protegido", Path = "OneDrive protegido", RiskLevel = RiskLevel.Protegido, CanCleanAutomatically = false, ClassificationReason = "Arquivos do OneDrive são protegidos e nunca são detalhados ou modificados." });
        }
    }

    private static bool IsOldSafeCandidate(FileInfo file, CleanupCategory category) => file.LastWriteTime < DateTime.Now.AddDays(-7) || category is CleanupCategory.WindowsUpdate or CleanupCategory.DeliveryOptimization;
    private static long SafeLength(FileInfo f) { try { return f.Length; } catch { return 0; } }
}
