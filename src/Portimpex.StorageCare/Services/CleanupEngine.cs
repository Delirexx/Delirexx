using Portimpex.StorageCare.Models;

namespace Portimpex.StorageCare.Services;

public sealed class CleanupEngine
{
    private readonly PathSafetyService _pathSafety;
    private readonly LogService _log;
    private readonly SafeFileEnumerator _enumerator;

    public CleanupEngine(PathSafetyService pathSafety, LogService log)
    {
        _pathSafety = pathSafety;
        _log = log;
        _enumerator = new SafeFileEnumerator(pathSafety, log);
    }

    public Task<CleanupSummary> CleanAsync(IEnumerable<AnalysisResult> selectedResults, IProgress<double>? progress, CancellationToken token) => Task.Run(() =>
    {
        _log.Info("Início da limpeza segura.");
        var summary = new CleanupSummary();
        var items = selectedResults.Where(r => r.Selected && r.CanCleanAutomatically && r.RiskLevel == RiskLevel.Seguro).ToList();
        var processed = 0;
        foreach (var result in items)
        {
            token.ThrowIfCancellationRequested();
            if (!_pathSafety.CanDelete(result.Path, result.Category))
            {
                summary.IgnoredItems++;
                summary.IgnoredPaths.Add(result.Path);
                _log.Warning("Ignorado por segurança: caminho protegido pelo OneDrive ou por política corporativa.");
                continue;
            }
            if (Directory.Exists(result.Path)) CleanDirectory(result.Path, result.Category, summary, token); else CleanFile(result.Path, result.Category, summary);
            progress?.Report(++processed * 100.0 / Math.Max(1, items.Count));
        }
        _log.Info($"Fim da limpeza segura. Liberado: {summary.BytesFreed} bytes; arquivos removidos: {summary.RemovedFiles}; itens ignorados: {summary.IgnoredItems}.");
        return summary;
    }, token);

    private void CleanDirectory(string directory, CleanupCategory category, CleanupSummary summary, CancellationToken token)
    {
        foreach (var file in _enumerator.EnumerateFiles(directory, token))
        {
            if (file.LastWriteTime > DateTime.Now.AddDays(-7)) continue;
            CleanFile(file.FullName, category, summary);
        }
    }

    private void CleanFile(string path, CleanupCategory category, CleanupSummary summary)
    {
        if (!_pathSafety.CanDelete(path, category))
        {
            summary.IgnoredItems++;
            summary.IgnoredPaths.Add(path);
            _log.Warning("Ignorado por segurança: caminho protegido pelo OneDrive ou por política corporativa.");
            return;
        }
        try
        {
            if (!File.Exists(path)) return;
            var info = new FileInfo(path);
            if (info.Attributes.HasFlag(FileAttributes.ReparsePoint)) { summary.IgnoredItems++; _log.Warning($"Symlink/junction ignorado: {path}"); return; }
            var size = info.Length;
            File.Delete(path);
            summary.BytesFreed += size;
            summary.RemovedFiles++;
            summary.RemovedPaths.Add(path);
            _log.Info($"Arquivo removido: {path}");
        }
        catch (UnauthorizedAccessException ex) { summary.IgnoredItems++; summary.Errors.Add(ex.Message); _log.Warning($"Acesso negado ao limpar arquivo: {ex.Message}"); }
        catch (IOException ex) { summary.IgnoredItems++; summary.Errors.Add(ex.Message); _log.Warning($"Arquivo em uso ou erro de E/S: {ex.Message}"); }
    }
}
