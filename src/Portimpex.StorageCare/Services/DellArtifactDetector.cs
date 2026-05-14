using Portimpex.StorageCare.Models;

namespace Portimpex.StorageCare.Services;

public sealed class DellArtifactDetector
{
    public IReadOnlyList<string> SuspiciousRoots()
    {
        var roots = new List<string>
        {
            @"C:\ProgramData\Dell", @"C:\ProgramData\Dell\SARemediation", @"C:\ProgramData\Dell\SupportAssist", @"C:\ProgramData\Dell\UpdateService",
            @"C:\ProgramData\Dell\CommandUpdate", @"C:\ProgramData\Dell\DellOptimizer", @"C:\ProgramData\SupportAssist", @"C:\ProgramData\PCDr", @"C:\ProgramData\PC-Doctor",
            @"C:\Program Files\Dell", @"C:\Program Files (x86)\Dell"
        };
        var users = Directory.Exists(@"C:\Users") ? Directory.GetDirectories(@"C:\Users") : Array.Empty<string>();
        foreach (var user in users)
        {
            roots.Add(Path.Combine(user, "AppData", "Local", "Dell"));
            roots.Add(Path.Combine(user, "AppData", "Local", "PCDr"));
            roots.Add(Path.Combine(user, "AppData", "Roaming", "Dell"));
            roots.Add(Path.Combine(user, "AppData", "Local", "Temp"));
            roots.Add(Path.Combine(user, "AppData", "Local", "CrashDumps"));
        }
        return roots;
    }

    public AnalysisResult Classify(string path, long sizeBytes = 0, int fileCount = 0, DateTimeOffset? newest = null)
    {
        var extension = Path.GetExtension(path);
        var inProgramFiles = path.Contains(@"Program Files\Dell", StringComparison.OrdinalIgnoreCase) || path.Contains(@"Program Files (x86)\Dell", StringComparison.OrdinalIgnoreCase);
        if (inProgramFiles || extension.Equals(".exe", StringComparison.OrdinalIgnoreCase) || extension.Equals(".dll", StringComparison.OrdinalIgnoreCase) || extension.Equals(".config", StringComparison.OrdinalIgnoreCase))
            return Result(path, sizeBytes, fileCount, newest, RiskLevel.NaoRecomendado, false, "Componente/binário Dell ou Program Files: análise permitida, limpeza automática bloqueada.", CleanupCategory.SistemaProtegido);
        if (IsSafeDellTemporary(path, newest))
            return Result(path, sizeBytes, fileCount, newest, RiskLevel.Seguro, true, "Log, dump, temporário ou cache Dell antigo fora de Program Files.", CleanupCategory.DellSeguro);
        if (path.Contains("driver", StringComparison.OrdinalIgnoreCase) || path.Contains("package", StringComparison.OrdinalIgnoreCase) || path.Contains("installer", StringComparison.OrdinalIgnoreCase) || path.Contains("remediation", StringComparison.OrdinalIgnoreCase) || path.Contains("SupportAssist", StringComparison.OrdinalIgnoreCase))
            return Result(path, sizeBytes, fileCount, newest, RiskLevel.Revisar, false, "Pacote, instalador, cache de atualização ou snapshot/remediation Dell requer revisão de TI.", CleanupCategory.DellRevisar);
        return Result(path, sizeBytes, fileCount, newest, RiskLevel.Revisar, false, "Artefato Dell identificado para revisão.", CleanupCategory.DellRevisar);
    }

    private static bool IsSafeDellTemporary(string path, DateTimeOffset? newest)
    {
        var ext = Path.GetExtension(path);
        var looksTemp = ext.Equals(".log", StringComparison.OrdinalIgnoreCase) || ext.Equals(".tmp", StringComparison.OrdinalIgnoreCase) || ext.Equals(".dmp", StringComparison.OrdinalIgnoreCase) || path.Contains("cache", StringComparison.OrdinalIgnoreCase) || path.Contains("temp", StringComparison.OrdinalIgnoreCase) || path.Contains("diagnostic", StringComparison.OrdinalIgnoreCase);
        var oldEnough = newest is null || newest.Value < DateTimeOffset.Now.AddDays(-7);
        return looksTemp && oldEnough && !path.Contains(@"Program Files", StringComparison.OrdinalIgnoreCase);
    }

    private static AnalysisResult Result(string path, long sizeBytes, int fileCount, DateTimeOffset? newest, RiskLevel risk, bool canClean, string reason, CleanupCategory category) => new()
    {
        Category = category, Subcategory = "Dell", Path = path, SizeBytes = sizeBytes, FileCount = fileCount, MostRecentFile = newest, RiskLevel = risk, CanCleanAutomatically = canClean, Selected = canClean, ClassificationReason = reason
    };
}
