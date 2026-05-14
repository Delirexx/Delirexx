using Portimpex.StorageCare.Models;

namespace Portimpex.StorageCare.Services;

public sealed class BrowserCacheAnalyzer
{
    public IEnumerable<AnalysisResult> Analyze(SafeFileEnumerator enumerator, CancellationToken token)
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var caches = new Dictionary<string, string>
        {
            ["Microsoft Edge Cache"] = Path.Combine(local, "Microsoft", "Edge", "User Data", "Default", "Cache"),
            ["Google Chrome Cache"] = Path.Combine(local, "Google", "Chrome", "User Data", "Default", "Cache"),
            ["Mozilla Firefox Cache"] = Path.Combine(local, "Mozilla", "Firefox", "Profiles")
        };
        foreach (var (name, path) in caches)
        {
            if (!Directory.Exists(path)) continue;
            var files = enumerator.EnumerateFiles(path, token).Where(IsSafeCacheFile).Take(200000).ToList();
            yield return new AnalysisResult { Category = CleanupCategory.BrowserCache, Subcategory = name, Path = path, SizeBytes = files.Sum(f => SafeLength(f)), FileCount = files.Count, RiskLevel = RiskLevel.Revisar, CanCleanAutomatically = false, Selected = false, ClassificationReason = "Cache de navegador analisado sem incluir senhas, cookies, favoritos, preferências, histórico ou perfis completos." };
        }
    }
    private static bool IsSafeCacheFile(FileInfo f) => !new[] { "Login Data", "Cookies", "Bookmarks", "Preferences", "History" }.Contains(f.Name, StringComparer.OrdinalIgnoreCase);
    private static long SafeLength(FileInfo f) { try { return f.Length; } catch { return 0; } }
}
